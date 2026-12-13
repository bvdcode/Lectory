// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal static class WhisperAudioExtractor
    {
        private const int BytesPerSecond = 4000;

        public static async Task ExtractAsync(MediaFile input, string outputPath, CancellationToken ct)
        {
            string format = input.ContentType switch
            {
                "audio/mp4" or "video/mp4" => "mov",
                "video/webm" => "matroska",
                "video/ogg" => "ogg",
                _ => throw new NotSupportedException("Unsupported source container for transcription."),
            };
            await RunAsync(["-f", format, "-i", input.PhysicalPath, "-map", "0:a:0?", "-vn", "-sn", "-dn",
                "-ac", "1", "-ar", "16000", "-c:a", "libmp3lame", "-b:a", "32k", "-f", "mp3", outputPath], ct);
        }

        public static async Task<(string Path, long OffsetMs)[]> SplitAsync(string path, DirectoryInfo directory, CancellationToken ct)
        {
            long seconds = Math.Clamp(new FileInfo(path).Length / (2 * BytesPerSecond), 1, 1800);
            string prefix = Guid.NewGuid().ToString("N");
            string index = System.IO.Path.Join(directory.FullName, prefix + ".csv");
            await RunAsync(["-f", "mp3", "-i", path, "-map", "0:a:0", "-c", "copy", "-f", "segment",
                "-segment_time", seconds.ToString(CultureInfo.InvariantCulture), "-reset_timestamps", "1",
                "-segment_list_type", "csv", "-segment_list", index,
                System.IO.Path.Join(directory.FullName, prefix + "-%05d.mp3")], ct);

            string[] lines = await File.ReadAllLinesAsync(index, ct);
            List<(string Path, long OffsetMs)> parts = [];
            foreach (string line in lines)
            {
                string[] fields = line.Split(',');
                if (fields.Length != 3 || fields[0] != System.IO.Path.GetFileName(fields[0]) || !fields[0].StartsWith(prefix, StringComparison.Ordinal)
                    || !double.TryParse(fields[1], CultureInfo.InvariantCulture, out double start) || !double.IsFinite(start) || start < 0)
                {
                    throw new InvalidDataException("ffmpeg returned an invalid segment index.");
                }
                parts.Add((System.IO.Path.Join(directory.FullName, fields[0]), checked((long)Math.Round(start * 1000))));
            }
            return [.. parts];
        }

        private static async Task RunAsync(string[] arguments, CancellationToken ct)
        {
            ProcessStartInfo start = new("ffmpeg")
            {
                UseShellExecute = false,
                RedirectStandardError = true,
            };
            foreach (string argument in (string[])["-nostdin", "-hide_banner", "-loglevel", "error", "-protocol_whitelist", "file", .. arguments])
            {
                start.ArgumentList.Add(argument);
            }

            using Process process = Process.Start(start) ?? throw new IOException("Could not start ffmpeg.");
            Task<string> errors = process.StandardError.ReadToEndAsync();
            try
            {
                await process.WaitForExitAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException) when (process.HasExited)
                {
                    await errors;
                    throw new OperationCanceledException(ct);
                }
                catch (Win32Exception) when (process.HasExited)
                {
                    await errors;
                    throw new OperationCanceledException(ct);
                }

                await process.WaitForExitAsync(CancellationToken.None);
                await errors;
                throw;
            }

            string error = (await errors).Trim();
            if (process.ExitCode != 0)
            {
                throw new InvalidDataException(error.Length <= 1000 ? error : error[^1000..]);
            }
        }
    }
}
