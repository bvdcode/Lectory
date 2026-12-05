// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace Lectory.Server.Services
{
    internal static partial class SubtitleFiles
    {
        internal const int MaxFileBytes = 2 * 1024 * 1024;
        internal const int MaxRequestBytes = MaxFileBytes + 8 * 1024;

        public static async Task<SubtitleCue[]?> ReadAsync(IFormFile file, string extension, CancellationToken ct)
        {
            if (file.Length is <= 0 or > MaxFileBytes || extension is not (".srt" or ".vtt"))
            {
                return null;
            }

            await using Stream stream = file.OpenReadStream();
            using StreamReader reader = new(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            string source = (await reader.ReadToEndAsync(ct)).TrimStart('\uFEFF').ReplaceLineEndings("\n");
            return Parse(source, extension == ".vtt");
        }

        private static SubtitleCue[]? Parse(string source, bool webVtt)
        {
            if (source.Contains('\0'))
            {
                return null;
            }

            string[] blocks = BlockSeparator().Split(source.Trim());
            int first = 0;
            if (webVtt)
            {
                string header = blocks[0].Split('\n', 2)[0];
                if (header != "WEBVTT" && !header.StartsWith("WEBVTT ", StringComparison.Ordinal)
                    && !header.StartsWith("WEBVTT\t", StringComparison.Ordinal))
                {
                    return null;
                }

                first = 1;
            }

            List<SubtitleCue> cues = [];
            for (int index = first; index < blocks.Length; index++)
            {
                string[] lines = blocks[index].Split('\n');
                string marker = lines[0].Trim();
                if (webVtt && (marker is "NOTE" or "STYLE" or "REGION"
                    || marker.StartsWith("NOTE ", StringComparison.Ordinal)
                    || marker.StartsWith("NOTE\t", StringComparison.Ordinal)))
                {
                    continue;
                }

                int timing = marker.Contains("-->", StringComparison.Ordinal) ? 0 : 1;
                if (lines.Length <= timing + 1)
                {
                    return null;
                }

                Match match = Timing().Match(lines[timing].Trim());
                if (!match.Success || !TryTimestamp(match.Groups[1].Value, webVtt, out long from)
                    || !TryTimestamp(match.Groups[2].Value, webVtt, out long to) || from >= to)
                {
                    return null;
                }

                string text = string.Join('\n', lines.Skip(timing + 1).Select(PlainText).Where(line => line.Length > 0));
                if (text.Length == 0 || text.Contains('\0'))
                {
                    return null;
                }

                cues.Add(new SubtitleCue(from, to, text));
            }

            return cues.Count > 0 ? cues.OrderBy(cue => cue.StartMs).ToArray() : null;
        }

        private static bool TryTimestamp(string value, bool webVtt, out long timestamp)
        {
            timestamp = 0;
            Match match = Timestamp().Match(value);
            Group hours = match.Groups[1];
            int h = 0;
            if (!match.Success || match.Groups[4].Value[0] != (webVtt ? '.' : ',')
                || (!webVtt && !hours.Success)
                || (hours.Success && !int.TryParse(hours.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out h)))
            {
                return false;
            }

            int m = int.Parse(match.Groups[2].ValueSpan, CultureInfo.InvariantCulture);
            int s = int.Parse(match.Groups[3].ValueSpan, CultureInfo.InvariantCulture);
            int ms = int.Parse(match.Groups[5].ValueSpan, CultureInfo.InvariantCulture);
            timestamp = ((h * 60L + m) * 60 + s) * 1_000 + ms;
            return true;
        }

        public static string Fingerprint(SubtitleCue[] cues) =>
            Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(cues)));

        public static string WriteWebVtt(IEnumerable<SubtitleCue> cues)
        {
            StringBuilder output = new("WEBVTT\n\n");
            foreach (SubtitleCue cue in cues)
            {
                output.Append(FormatTimestamp(cue.StartMs)).Append(" --> ").Append(FormatTimestamp(cue.EndMs))
                    .Append('\n').Append(Escape(cue.Text)).Append("\n\n");
            }

            return output.ToString();
        }

        private static string PlainText(string line) =>
            WebUtility.HtmlDecode(CueMarkup().Replace(line, "")).ReplaceLineEndings(" ").Trim();

        private static string Escape(string text) => text
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

        private static string FormatTimestamp(long milliseconds) => FormattableString.Invariant(
            $"{milliseconds / 3_600_000:00}:{milliseconds / 60_000 % 60:00}:{milliseconds / 1_000 % 60:00}.{milliseconds % 1_000:000}");

        [GeneratedRegex(@"\n[\t ]*\n[\t \n]*", RegexOptions.NonBacktracking)]
        private static partial Regex BlockSeparator();

        [GeneratedRegex(@"^(\S+)[\t ]+-->[\t ]+(\S+)(?:[\t ].*)?$", RegexOptions.NonBacktracking)]
        private static partial Regex Timing();

        [GeneratedRegex(@"^(?:([0-9]{2,}):)?([0-5][0-9]):([0-5][0-9])([.,])([0-9]{3})$", RegexOptions.NonBacktracking)]
        private static partial Regex Timestamp();

        [GeneratedRegex(@"</?(?:b|i|u|c|v|lang|ruby|rt|font)(?:[.\t ][^<>]*)?>|<[0-9:.]+>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
        private static partial Regex CueMarkup();
    }
}
