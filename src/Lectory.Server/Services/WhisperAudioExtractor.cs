// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Mediana;
using Mediana.Codecs.Aac;
using Mediana.Codecs.Ac3;
using Mediana.Codecs.Mp3;
using Mediana.Codecs.Opus;
using Mediana.Codecs.Vorbis;
using Mediana.Containers.Matroska;
using Mediana.Containers.Mp3;
using Mediana.Containers.Mp4;
using Mediana.Containers.Ogg;
using Mediana.Core;
using Mediana.Core.Audio;
using Mediana.Core.Memory;
using Mediana.Core.Timing;
using Mediana.Execution;
using Mediana.IO;
using Mediana.Processing.Audio;

namespace Lectory.Server.Services
{
    internal static class WhisperAudioExtractor
    {
        private const int SampleRate = 16_000;
        private const int BitRate = 32_000;
        private const long Budget = 192 * 1024 * 1024;
        private static readonly MediaEngine Engine = new MediaEngineBuilder()
            .AddContainer(new Mp4ReaderFactory(new() { TimestampMode = Mp4TimestampMode.LinearMovie }))
            .AddContainer(new MatroskaReaderFactory())
            .AddContainer(new OggReaderFactory())
            .AddAudioDecoder(new AacDecoderFactory())
            .AddAudioDecoder(new Ac3DecoderFactory())
            .AddAudioDecoder(new Eac3DecoderFactory())
            .AddAudioDecoder(new Mp3DecoderFactory())
            .AddAudioDecoder(new OpusDecoderFactory())
            .AddAudioDecoder(new VorbisDecoderFactory())
            .Build();

        public static async Task<long?> ExtractAsync(MediaFile input, string outputPath, CancellationToken ct)
        {
            MediaBufferAllocator allocator = new(Budget);
            await using RandomAccessStreamByteSource source = new(File.OpenRead(input.PhysicalPath));
            await using ContainerSession container = await Engine.OpenContainerAsync(source, allocator, new() { BufferBudgetBytes = Budget }, ct);
            EncodedStreamInfo? track = container.Streams.FirstOrDefault(stream => stream.Kind == MediaKind.Audio);
            if (track is null)
            {
                return null;
            }

            await using AudioSession audio = Engine.OpenAudio(container, track.StreamIndex, ct);
            using AudioFrame first = await audio.ReadFrameAsync(ct) ?? throw new InvalidDataException("The audio track contains no samples.");
            AudioChannelMixer mixer = AudioDownmix.CreateMono(first.Format);
            long samples = 0;
            await using MonoAudioReader mono = new(ReadAsync, mixer, SampleRate, allocator, AudioSampleFormat.Float32);
            AudioFormat format = new(SampleRate, AudioSampleFormat.Float32, AudioStorageLayout.Interleaved, "front-center");
            using Mp3Encoder encoder = Mp3Encoder.Create(format, new(1, SampleRate), allocator, new() { BitRate = BitRate });
            await using FileStream output = new(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using Mp3Writer writer = Mp3Writer.Create(output, [encoder.Stream], allocator);
            await MediaOperations.EncodeAudioAsync(mono.ReadFrameAsync, encoder, writer, cancellationToken: ct);
            return first.Timestamp?.Rescale(new TimeBase(1, 1000), TimestampRounding.NearestEven).Value ?? 0;

            async ValueTask<AudioFrame?> ReadAsync(CancellationToken token)
            {
                using AudioFrame? frame = samples == 0 ? first.Retain() : await audio.ReadFrameAsync(token);
                if (frame is null)
                {
                    return null;
                }
                MediaTimestamp time = new(samples, new TimeBase(1, frame.Format.SampleRate));
                samples = checked(samples + frame.SamplesPerChannel);
                return frame.RetainWithTimestamp(time);
            }
        }

        public static async Task<(string Path, long OffsetMs)[]> SplitAsync(string path, DirectoryInfo directory, CancellationToken ct)
        {
            MediaBufferAllocator allocator = new(Budget);
            await using RandomAccessStreamByteSource source = new(File.OpenRead(path));
            await using Mp3Reader reader = await Mp3Reader.OpenAsync(source, allocator, cancellationToken: ct);
            if (reader.VbrInfo?.FrameCount is not uint count || count < 2)
            {
                return [];
            }

            uint middle = count / 2;
            string left = await WritePartAsync(middle);
            string right = await WritePartAsync(count - middle);
            long offset = (long)middle * reader.FirstFrame.SamplesPerFrame * 1000 / reader.FirstFrame.SampleRate;
            return [(left, 0), (right, offset)];

            async Task<string> WritePartAsync(uint frames)
            {
                string output = Path.Join(directory.FullName, $"{Guid.NewGuid():N}.mp3");
                await using FileStream file = new(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await using Mp3Writer writer = Mp3Writer.Create(file, reader.Streams, allocator);
                for (uint index = 0; index < frames; index++)
                {
                    using MediaPacket packet = await reader.ReadPacketAsync(ct) ?? throw new InvalidDataException("Incomplete MP3 stream.");
                    await writer.WritePacketAsync(packet, ct);
                }
                await writer.CompleteAsync(ct);
                return output;
            }
        }
    }
}
