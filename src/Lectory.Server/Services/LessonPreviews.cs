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
using Mediana.Core.Timing;
using Mediana.Core.Video;
using Mediana.IO;
using Mediana.Processing;
using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class LessonPreviews(MediaLibrary media, ILogger<LessonPreviews> logger) : IDisposable
    {
        private const long Budget = 192 * 1024 * 1024;
        private readonly SemaphoreSlim _workers = new(1);
        private readonly MediaEngine _engine = new MediaEngineBuilder().AddContainer(new Mp4ReaderFactory(new() { TimestampMode = Mp4TimestampMode.LinearMovie }))
            .AddContainer(new MatroskaReaderFactory()).AddContainer(new OggReaderFactory())
            .AddVideoDecoder(new H264DecoderFactory()).AddVideoDecoder(new HevcDecoderFactory()).AddVideoDecoder(new Av1DecoderFactory())
            .AddVideoDecoder(new Vp8DecoderFactory()).AddVideoDecoder(new Vp9DecoderFactory()).AddVideoDecoder(new TheoraDecoderFactory()).Build();

        public async Task<string?> PrepareAsync(string relative, CancellationToken ct)
        {
            if (media.FindFile(relative) is not { } file) { return null; }
            FileInfo source = new(file.PhysicalPath);
            string key = WatchedTimeline.VideoKey($"{relative}|{source.Length}|{source.LastWriteTimeUtc.Ticks}");
            string target = $"previews/{key}.png";
            if (media.ResolveFile(target) is string cached) { return cached; }
            await _workers.WaitAsync(ct);
            try
            {
                if (media.ResolveFile(target) is string ready) { return ready; }
                if (media.ResolveFile($"previews/{key}.unsupported") is not null) { return null; }
                DirectoryInfo folder = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root),"previews");
                string draft = Path.Join(folder.FullName,Guid.NewGuid().ToString("N")+".tmp");
                try
                {
                    await RenderAsync(source.FullName,draft,ct);
                    string output = Path.Join(folder.FullName,key+".png");
                    File.Move(draft,output,true);
                    return output;
                }
                catch (Exception e) when (e is InvalidDataException or NotSupportedException or ArgumentException or InvalidOperationException or OverflowException or EndOfStreamException)
                {
                    logger.LogInformation(e,"Preview unavailable for {Video}",relative);
                    await File.WriteAllBytesAsync(Path.Join(folder.FullName,key+".unsupported"),[],ct);
                    return null;
                }
                finally { File.Delete(draft); }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { logger.LogWarning(e,"Preview storage unavailable for {Video}",relative); return null; }
            finally { _workers.Release(); }
        }

        public async Task<bool> IsVideoAsync(string file,string extension,CancellationToken ct)
        {
            string expected = extension switch { "mp4" or "m4v" => "mp4", "ogv" => "ogg", "webm" => "webm",
                _ => throw new ArgumentOutOfRangeException(nameof(extension)) };
            try
            {
                await using RandomAccessStreamByteSource source = new(File.OpenRead(file));
                await using ContainerSession container = await _engine.OpenContainerAsync(source,new MediaOpenOptions { BufferBudgetBytes=Budget },ct);
                return container.Info.FormatId == expected && container.Streams.Any(stream => stream.Kind == MediaKind.Video);
            }
            catch (Exception e) when (e is InvalidDataException or NotSupportedException or ArgumentException or InvalidOperationException or OverflowException or EndOfStreamException)
            {
                logger.LogInformation(e,"Unreadable video upload");
                return false;
            }
        }

        private async Task RenderAsync(string file,string output,CancellationToken ct)
        {
            await using RandomAccessStreamByteSource source = new(File.OpenRead(file));
            await using ContainerSession container = await _engine.OpenContainerAsync(source,new MediaOpenOptions { BufferBudgetBytes=Budget },ct);
            MediaTimestamp time = new(0,TimeBase.TimeSpanTicks);
            if (container.Info.DeclaredDuration is MediaDuration duration)
            {
                long ticks = new MediaTimestamp(duration.Value,duration.TimeBase).Rescale(TimeBase.TimeSpanTicks,TimestampRounding.Floor).Value;
                time = new(ticks > 3 * TimeSpan.TicksPerSecond ? 3 * TimeSpan.TicksPerSecond : Math.Max(0,ticks/2),TimeBase.TimeSpanTicks);
            }
            await using VideoSession video = _engine.OpenVideo(container,cancellationToken:ct);
            if (video.CanSeek) { await video.SeekAsync(time,ct); }
            using VideoFrame frame = await video.ReadFrameAtOrAfterAsync(time,ct) ?? throw new InvalidDataException("Missing preview frame.");
            MediaBufferAllocator allocator = new(Budget);
            using VideoFrame preview = SrgbPreview.Fit(frame,SdrPreviewColorPolicy.Resolve(frame.Format),
                video.Stream.DisplayMatrix ?? VideoDisplayMatrix.Identity, 480,270,allocator,ct);
            await using FileStream destination = new(output,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            await PngEncoder.EncodeAsync(preview,destination,allocator,ct);
        }

        public void Dispose() => _workers.Dispose();
    }
}
