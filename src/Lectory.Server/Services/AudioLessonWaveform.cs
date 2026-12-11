// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Mediana;
using Mediana.Codecs.Aac;
using Mediana.Containers;
using Mediana.Containers.Mp4;
using Mediana.Core.Audio;
using Mediana.Core.Memory;
using Mediana.IO;
using Mediana.Processing.Audio;
using System.Globalization;
using System.Text;

namespace Lectory.Server.Services
{
    internal class AudioLessonWaveform(MediaLibrary media, ILogger<AudioLessonWaveform> logger) : IDisposable
    {
        internal const string Suffix = ".wave.svg";
        private const int BarCount = 20;
        private const long Budget = 192 * 1024 * 1024;
        private readonly SemaphoreSlim _worker = new(1);
        private readonly MediaEngine _engine = new MediaEngineBuilder()
            .AddContainer(new Mp4ReaderFactory(new() { TimestampMode = Mp4TimestampMode.LinearMovie }))
            .AddAudioDecoder(new AacDecoderFactory()).Build();

        public async Task<string?> PrepareAsync(string path, CancellationToken ct)
        {
            if (media.FindFile(path) is not MediaFile audio)
            {
                return null;
            }
            string name = audio.ReadVideoRevision(path) + Suffix;
            string relative = "previews/" + name;
            if (media.ResolveFile(relative) is string cached)
            {
                return cached;
            }

            await _worker.WaitAsync(ct);
            try
            {
                if (media.ResolveFile(relative) is string ready)
                {
                    return ready;
                }
                using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
                budget.CancelAfter(TimeSpan.FromMinutes(2));
                List<AudioLevel> levels = await ReadLevelsAsync(audio.PhysicalPath, budget.Token);
                if (levels.Count == 0)
                {
                    return null;
                }
                DirectoryInfo folder = MediaLibrary.CreateStorageDirectory(Directory.CreateDirectory(media.Root), "previews");
                string draft = Path.Join(folder.FullName, $"{Guid.NewGuid():N}.tmp");
                try
                {
                    string output = Path.Join(folder.FullName, name);
                    await File.WriteAllTextAsync(draft, Render(Amplitudes(levels)), budget.Token);
                    File.Move(draft, output, overwrite: true);
                    return output;
                }
                finally
                {
                    File.Delete(draft);
                }
            }
            catch (Exception exception) when (exception is InvalidDataException or NotSupportedException
                or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or OverflowException
                || (exception is OperationCanceledException && !ct.IsCancellationRequested))
            {
                logger.LogWarning("Audio waveform unavailable for {Audio}: {Reason}", audio.PhysicalPath, exception.Message);
                return null;
            }
            finally
            {
                _worker.Release();
            }
        }

        private async Task<List<AudioLevel>> ReadLevelsAsync(string path, CancellationToken ct)
        {
            await using RandomAccessStreamByteSource source = new(File.OpenRead(path));
            await using ContainerSession container = await _engine.OpenContainerAsync(source, new MediaOpenOptions { BufferBudgetBytes = Budget }, ct);
            await using AudioSession audio = _engine.OpenAudio(container, cancellationToken: ct);
            AudioFrame? first = await audio.ReadFrameAsync(ct);
            if (first is null)
            {
                return [];
            }

            try
            {
                AudioChannelMixer mono = AudioDownmix.CreateMono(first.Format);
                AudioWaveformOptions options = new(400, 40) { SampleFormat = AudioSampleFormat.Signed16 };
                await using AudioWaveformReader waveform = new(ReadFrameAsync, mono, options, new MediaBufferAllocator(Budget));
                List<AudioLevel> levels = [];
                while (await waveform.ReadLevelAsync(ct) is AudioLevel level)
                {
                    levels.Add(level);
                }
                return levels;
            }
            finally
            {
                first?.Dispose();
            }

            ValueTask<AudioFrame?> ReadFrameAsync(CancellationToken token)
            {
                AudioFrame? pending = first;
                first = null;
                return pending is null ? audio.ReadFrameAsync(token) : ValueTask.FromResult<AudioFrame?>(pending);
            }
        }

        private static double[] Amplitudes(List<AudioLevel> levels)
        {
            double[] bars = new double[BarCount];
            long samples = levels[^1].StartSample + levels[^1].SampleCount;
            int index = 0;
            for (int bar = 0; bar < bars.Length; bar++)
            {
                double start = bar * (double)samples / bars.Length;
                double end = (bar + 1) * (double)samples / bars.Length;
                double energy = 0;
                while (index < levels.Count)
                {
                    AudioLevel level = levels[index];
                    long levelEnd = level.StartSample + level.SampleCount;
                    double overlap = Math.Max(0, Math.Min(end, levelEnd) - Math.Max(start, level.StartSample));
                    energy += overlap * level.RootMeanSquare * level.RootMeanSquare;
                    if (levelEnd > end)
                    {
                        break;
                    }
                    index++;
                }
                bars[bar] = Math.Pow(energy / Math.Max(1, end - start), 0.275);
            }
            return bars;
        }

        private static string Render(double[] bars)
        {
            double maximum = bars.Max();
            StringBuilder svg = new("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 240 120\"><g stroke=\"#4eac84\" stroke-width=\"5\" stroke-linecap=\"round\">");
            for (int bar = 0; bar < bars.Length; bar++)
            {
                double taper = Math.Min(1, Math.Min(bar + 1, bars.Length - bar) / 3.0);
                double amplitude = maximum > 0 && double.IsFinite(maximum) ? bars[bar] / maximum : 0;
                double half = Math.Max(1, amplitude * taper * 42);
                int x = 16 + bar * 11;
                svg.Append(CultureInfo.InvariantCulture, $"<path d=\"M{x} {60 - half:F2}V{60 + half:F2}\"/>");
            }
            return svg.Append("</g></svg>").ToString();
        }

        public void Dispose() => _worker.Dispose();
    }
}
