// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Mediana;
using Mediana.Codecs.Av1;
using Mediana.Codecs.H264;
using Mediana.Codecs.Hevc;
using Mediana.Codecs.Png;
using Mediana.Codecs.Theora;
using Mediana.Codecs.Vp8;
using Mediana.Codecs.Vp9;
using Mediana.Containers.Matroska;
using Mediana.Containers.Mp4;
using Mediana.Containers.Ogg;
using Mediana.Core;
using Mediana.Core.Memory;
using Mediana.Core.Metadata;
using Mediana.Core.Timing;
using Mediana.Core.Video;
using Mediana.IO;
using Mediana.Processing;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Mediana.Containers;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;

namespace Lectory.Server.Services
{
    internal class LessonPreviews(MediaLibrary media, IMemoryCache cache, ILogger<LessonPreviews> logger) : IDisposable
    {
        private const long Budget = 192 * 1024 * 1024;
        internal const string PosterSuffix = ".poster";
        private const int PosterMaximumEdge = 1920;
        private const int ThumbnailMaximumWidth = 480;
        private const int ThumbnailMaximumHeight = 270;
        private const string PreviewFailureVersion = "4";
        private static readonly TimeSpan VideoInfoLifetime = TimeSpan.FromMinutes(15);
        private readonly SemaphoreSlim _workers = new(1);
        private readonly MediaEngine _engine = new MediaEngineBuilder().AddContainer(new Mp4ReaderFactory(new() { TimestampMode = Mp4TimestampMode.LinearMovie }))
            .AddContainer(new MatroskaReaderFactory()).AddContainer(new OggReaderFactory())
            .AddVideoDecoder(new H264DecoderFactory()).AddVideoDecoder(new HevcDecoderFactory()).AddVideoDecoder(new Av1DecoderFactory())
            .AddVideoDecoder(new Vp8DecoderFactory()).AddVideoDecoder(new Vp9DecoderFactory()).AddVideoDecoder(new TheoraDecoderFactory())
            .AddStreamMetadataReader(new H264StreamMetadataReader())
            .AddStreamMetadataReader(new HevcStreamMetadataReader()).Build();

        public async Task<LessonVideoInfoDto?> ReadVideoInfoAsync(MediaFile file, CancellationToken ct)
        {
            try
            {
                FileInfo source = new(file.PhysicalPath);
                long size = source.Length;
                (string, long, DateTime) key = (source.FullName, size, source.LastWriteTimeUtc);
                return await cache.GetOrCreateAsync(key, entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = VideoInfoLifetime;
                    return ProbeVideoInfoAsync(source.FullName, size, ct);
                });
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Video metadata unavailable for {Video}", file.PhysicalPath);
                return null;
            }
        }

        private async Task<LessonVideoInfoDto?> ProbeVideoInfoAsync(string path, long size, CancellationToken ct)
        {
            try
            {
                await using RandomAccessStreamByteSource bytes = new(
                    new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, useAsync: true));
                MediaInfo info = await _engine.ProbeAsync(bytes, new MediaOpenOptions { BufferBudgetBytes = Budget }, ct);
                EncodedStreamInfo? video = info.Streams.FirstOrDefault(stream => stream.Kind == MediaKind.Video);
                if (video is null || info.Container is not { } container)
                {
                    return null;
                }

                VideoStreamConfiguration? configuration =
                    (info.StreamMetadata.GetValueOrDefault(video.StreamIndex) as VideoStreamMetadata)?.Configurations[0];
                ContainerStreamInfo? track = container.StreamInfo?.GetValueOrDefault(video.StreamIndex);
                FrameRate? rate = track?.AverageFrameRate ?? track?.NominalFrameRate ?? configuration?.NominalFrameRate;
                double? duration = info.Duration is MediaDuration interval
                    ? interval.Value * (double)interval.TimeBase.Numerator / interval.TimeBase.Denominator
                    : null;
                string[] audioCodecs = info.Streams.Where(stream => stream.Kind == MediaKind.Audio)
                    .Select(stream => stream.CodecId).Distinct(StringComparer.Ordinal).ToArray();
                bool recommended = container.FormatId == "mp4" && video.CodecId == "h264"
                    && audioCodecs.All(codec => codec == "aac");
                return new(size, container.FormatId, video.CodecId, audioCodecs,
                    configuration?.Width, configuration?.Height, duration, rate?.ToDouble(), recommended);
            }
            catch (Exception exception) when (exception is InvalidDataException or NotSupportedException or ArgumentException
                or InvalidOperationException or OverflowException or EndOfStreamException)
            {
                logger.LogWarning("Video metadata unavailable for {Video}: {Reason}", path, exception.Message);
                return null;
            }
        }

        public async Task<LessonTimeline?> ReadTimelineAsync(string relative, CancellationToken ct)
        {
            if (media.FindFile(relative) is not MediaFile file)
            {
                return null;
            }

            string revision = file.ReadVideoRevision(relative);
            LessonVideoInfoDto? info = await ReadVideoInfoAsync(file, ct);
            if (info?.DurationSeconds is not double duration || !double.IsFinite(duration)
                || duration <= 0 || duration >= TimeSpan.MaxValue.TotalSeconds)
            {
                return null;
            }

            return new LessonTimeline(file, revision, Math.Max(1, (long)Math.Ceiling(duration * 1000)));
        }

        public Task<string?> PrepareTimelineFrameAsync(LessonTimeline timeline, int index, CancellationToken ct)
            => PrepareFrameAsync(timeline.Video, index.ToString(CultureInfo.InvariantCulture),
                timeline.Revision + LessonTimeline.FolderSuffix, LessonTimeline.Width, LessonTimeline.Height,
                index * timeline.StepMs, ct);

        public Task<string?> PrepareAsync(string relative, bool poster, CancellationToken ct)
        {
            if (media.FindFile(relative) is not MediaFile file)
            {
                return Task.FromResult<string?>(null);
            }

            string revision = file.ReadVideoRevision(relative);
            return PrepareFrameAsync(file, poster ? revision + PosterSuffix : revision, null,
                poster ? PosterMaximumEdge : ThumbnailMaximumWidth,
                poster ? PosterMaximumEdge : ThumbnailMaximumHeight, null, ct);
        }

        private async Task<string?> PrepareFrameAsync(MediaFile file, string key, string? subfolder, int width,
            int height, long? timelineMs, CancellationToken ct)
        {
            string location = subfolder is null ? "previews" : $"previews/{subfolder}";
            string target = $"{location}/{key}.png";
            if (media.ResolveFile(target) is string cached) { return cached; }
            await _workers.WaitAsync(ct);
            try
            {
                if (media.ResolveFile(target) is string ready) { return ready; }
                if (media.ResolveFile($"{location}/{key}.unsupported") is string failure
                    && await File.ReadAllTextAsync(failure, ct) == PreviewFailureVersion)
                {
                    return null;
                }
                DirectoryInfo folder = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), "previews");
                if (subfolder is not null)
                {
                    folder = MediaLibrary.CreateStorageDirectory(folder, subfolder);
                }
                string draft = Path.Join(folder.FullName, Guid.NewGuid().ToString("N") + ".tmp");
                string failurePath = Path.Join(folder.FullName, key + ".unsupported");
                try
                {
                    await RenderAsync(file.PhysicalPath, draft, width, height, timelineMs, ct);
                    string output = Path.Join(folder.FullName, key + ".png");
                    File.Move(draft, output, true);
                    File.Delete(failurePath);
                    return output;
                }
                catch (Exception exception) when (exception is InvalidDataException or NotSupportedException or ArgumentException
                    or InvalidOperationException or OverflowException or EndOfStreamException)
                {
                    logger.LogWarning("Preview unavailable for {Video}: {Reason}", file.PhysicalPath, exception.Message);
                    await File.WriteAllTextAsync(failurePath, PreviewFailureVersion, ct);
                    return null;
                }
                finally { File.Delete(draft); }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Preview storage unavailable for {Video}", file.PhysicalPath);
                return null;
            }
            finally { _workers.Release(); }
        }

        public async Task<VideoFileStatus> ValidateVideoAsync(string file, string extension, CancellationToken ct)
        {
            string expected = extension switch { "mp4" or "m4v" or "m4a" => "mp4", "ogv" => "ogg", "webm" => "webm",
                _ => throw new ArgumentOutOfRangeException(nameof(extension)) };
            try
            {
                await using RandomAccessStreamByteSource source = new(File.OpenRead(file));
                await using ContainerSession container = await _engine.OpenContainerAsync(source,new MediaOpenOptions { BufferBudgetBytes=Budget },ct);
                if (container.Info.FormatId != expected)
                {
                    return VideoFileStatus.ContainerMismatch;
                }
                if (extension == "m4a")
                {
                    return container.Streams.Count == 1 && container.Streams[0] is { Kind: MediaKind.Audio, CodecId: "aac" }
                        ? VideoFileStatus.Valid : VideoFileStatus.InvalidAudioTracks;
                }
                return container.Streams.Any(stream => stream.Kind == MediaKind.Video)
                    ? VideoFileStatus.Valid
                    : VideoFileStatus.MissingVideoTrack;
            }
            catch (Exception e) when (e is InvalidDataException or NotSupportedException or ArgumentException or InvalidOperationException or OverflowException or EndOfStreamException)
            {
                logger.LogInformation(e,"Unreadable video upload");
                return VideoFileStatus.UnreadableContainer;
            }
        }

        private async Task RenderAsync(string file, string output, int width, int height, long? timelineMs, CancellationToken ct)
        {
            await using RandomAccessStreamByteSource source = new(File.OpenRead(file));
            await using ContainerSession container = await _engine.OpenContainerAsync(source,new MediaOpenOptions { BufferBudgetBytes=Budget },ct);
            MediaTimestamp time = new(0,TimeBase.TimeSpanTicks);
            if (timelineMs is long offset)
            {
                time = new MediaTimestamp(offset * TimeSpan.TicksPerMillisecond, TimeBase.TimeSpanTicks);
            }
            else if (container.Info.DeclaredDuration is MediaDuration duration)
            {
                long ticks = new MediaTimestamp(duration.Value,duration.TimeBase).Rescale(TimeBase.TimeSpanTicks,TimestampRounding.Floor).Value;
                time = new(ticks > 3 * TimeSpan.TicksPerSecond ? 3 * TimeSpan.TicksPerSecond : Math.Max(0,ticks/2),TimeBase.TimeSpanTicks);
            }
            await using VideoSession video = _engine.OpenVideo(container,cancellationToken:ct);
            if (video.CanSeek) { await video.SeekAsync(time,ct); }
            using VideoFrame frame = await video.ReadFrameAtOrAfterAsync(time,ct) ?? throw new InvalidDataException("Missing preview frame.");
            MediaBufferAllocator allocator = new(Budget);
            using VideoFrame preview = SrgbPreview.Fit(frame, SdrPreviewColorPolicy.Resolve(frame.Format),
                video.Stream.DisplayMatrix ?? VideoDisplayMatrix.Identity, width, height, SampleAspectRatio.Square, allocator, ct);
            await using FileStream destination = new(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using VideoFrame image = timelineMs is not null ? PadTimelineFrame(preview, width, height, allocator, ct) : preview.Retain();
            await PngEncoder.EncodeAsync(image, destination, allocator, ct);
        }

        private static VideoFrame PadTimelineFrame(VideoFrame frame, int width, int height,
            MediaBufferAllocator allocator, CancellationToken ct)
        {
            int bytesPerPixel = VideoPixelFormat.Rgba32.Planes[0].BytesPerElement;
            int stride = width * bytesPerPixel;
            byte[] pixels = new byte[stride * height];
            int left = (width - frame.Format.Width) / 2 * bytesPerPixel;
            int top = (height - frame.Format.Height) / 2;
            for (int row = 0; row < frame.Format.Height; row++)
            {
                frame.GetRow(0, row).CopyTo(pixels.AsSpan((row + top) * stride + left));
            }
            return RgbaFrame.CopyFrom(pixels, width, height, frame.Format.Color!, allocator, SampleAspectRatio.Square, ct);
        }

        public void Dispose() => _workers.Dispose();
    }
}
