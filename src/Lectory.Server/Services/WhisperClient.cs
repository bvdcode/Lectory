// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Lectory.Server.Models;

namespace Lectory.Server.Services
{
    internal class WhisperClient(HttpClient http, ILogger<WhisperClient> logger)
    {
        private const int MaximumSplitDepth = 8;

        public async Task<string[]> ModelsAsync(Uri endpoint, CancellationToken ct)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            using HttpResponseMessage response = await http.GetAsync(endpoint, timeout.Token);
            response.EnsureSuccessStatusCode();
            using Stream stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("Whisper did not return a model list.");
            }

            SortedSet<string> models = new(StringComparer.Ordinal);
            foreach (JsonElement model in data.EnumerateArray())
            {
                if (model.ValueKind != JsonValueKind.Object
                    || (model.TryGetProperty("task", out JsonElement task) && task.ValueKind == JsonValueKind.String
                        && task.GetString() != "automatic-speech-recognition"))
                {
                    continue;
                }
                if (model.TryGetProperty("id", out JsonElement id)
                    && id.ValueKind == JsonValueKind.String && id.GetString() is { Length: > 0 and <= 256 } name)
                {
                    models.Add(name);
                }
            }
            return [.. models];
        }

        public async Task<(string? Language, bool Uncertain)> TranscribeAsync(Uri endpoint, WhisperSettings settings, string path,
            DirectoryInfo directory, List<SubtitleCue> cues, long offsetMs, int depth, CancellationToken ct,
            string? requestedLanguage = null)
        {
            int initialCount = cues.Count;
            try
            {
                WhisperTranscript transcript = await RequestAsync(endpoint, settings, path, requestedLanguage, ct);
                return AppendTranscript(transcript, requestedLanguage, offsetMs, initialCount, cues);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.RequestEntityTooLarge && depth < MaximumSplitDepth)
            {
                (string Path, long OffsetMs)[] parts = await WhisperAudioExtractor.SplitAsync(path, directory, ct);
                if (parts.Length < 2)
                {
                    throw;
                }
                return await TranscribePartsAsync(endpoint, settings, parts, directory, cues, offsetMs, depth,
                    initialCount, ct, requestedLanguage);
            }
        }

        private async Task<(string? Language, bool Uncertain)> TranscribePartsAsync(Uri endpoint, WhisperSettings settings,
            (string Path, long OffsetMs)[] parts, DirectoryInfo directory, List<SubtitleCue> cues, long offsetMs, int depth,
            int initialCount, CancellationToken ct, string? requestedLanguage)
        {
            logger.LogInformation("Whisper returned HTTP 413. Retrying with {Parts} audio segments", parts.Length);
            string? language = null;
            bool uncertain = false;
            foreach ((string item, long start) in parts)
            {
                (string? detected, bool rejected) = await TranscribeAsync(endpoint, settings, item, directory, cues,
                    offsetMs + start, depth + 1, ct, requestedLanguage);
                language ??= detected;
                uncertain |= rejected;
            }
            return (language, uncertain && cues.Count == initialCount);
        }

        private (string? Language, bool Uncertain) AppendTranscript(WhisperTranscript transcript, string? requestedLanguage,
            long offsetMs, int initialCount, List<SubtitleCue> cues)
        {
            if (transcript.UncertainSegment() is WhisperSegment segment)
            {
                logger.LogInformation("Skipping isolated Whisper segment of {SpeechSeconds:F2}s in {Duration:F2}s of audio, no_speech_prob={Probability:F3}",
                    segment.End - segment.Start, transcript.Duration, segment.NoSpeechProbability);
                return (null, true);
            }

            cues.AddRange(WhisperSubtitleCues.Create(transcript, offsetMs));
            return (cues.Count > initialCount ? requestedLanguage ?? Language(transcript.Language) : null, false);
        }

        private async Task<WhisperTranscript> RequestAsync(Uri endpoint, WhisperSettings settings, string path,
            string? requestedLanguage, CancellationToken ct)
        {
            await using FileStream audio = File.OpenRead(path);
            using MultipartFormDataContent form = new();
            StreamContent file = new(audio);
            file.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
            form.Add(file, "file", "lesson.mp3");
            form.Add(new StringContent(settings.Model), "model");
            form.Add(new StringContent("verbose_json"), "response_format");
            form.Add(new StringContent("segment"), "timestamp_granularities[]");
            form.Add(new StringContent("word"), "timestamp_granularities[]");
            if (requestedLanguage is not null)
            {
                form.Add(new StringContent(requestedLanguage), "language");
            }
            if (settings.Prompt.Length > 0)
            {
                form.Add(new StringContent(settings.Prompt), "prompt");
            }

            logger.LogInformation("Sending {Bytes} audio bytes to Whisper using model {Model}", audio.Length, settings.Model);
            using HttpResponseMessage response = await http.PostAsync(endpoint, form, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    FormattableString.Invariant($"Whisper returned HTTP {(int)response.StatusCode} for {audio.Length} audio bytes."),
                    null, response.StatusCode);
            }
            return await response.Content.ReadFromJsonAsync<WhisperTranscript>(ct)
                ?? throw new InvalidDataException("Whisper returned an empty transcription.");
        }

        private static string? Language(string? language)
        {
            string label = language?.Trim() ?? "";
            CultureInfo? culture = CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                .FirstOrDefault(item => item.Name.Length > 0 && (label.Equals(item.Name, StringComparison.OrdinalIgnoreCase)
                    || label.Equals(item.EnglishName, StringComparison.OrdinalIgnoreCase)));
            return culture?.Name;
        }
    }
}
