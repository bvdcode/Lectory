// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Lectory.Tests
{
    public class WhisperConfidenceTests
    {
        [TestCase(17.676, 0.44, 0.4541, "Huh?", true)]
        [TestCase(35.496, 0.54, 0.5737, "Bye.", true)]
        [TestCase(209.268, 1.28, 0.98, "Sound", true)]
        [TestCase(18.83, 0.60, 0.244, "Сейчас.", false)]
        [TestCase(21.42, 2.64, 0.4976, "זה מקליט", false)]
        [TestCase(1.2, 0.6, 0.65, "Hello!", false)]
        [TestCase(60, 0.8, 0.8, "On your left.", false)]
        [TestCase(60, 1.6, 0.9, "Long pause", false)]
        [TestCase(60, 0.5, null, "Yes.", false)]
        [TestCase(null, 0.5, 0.9, "Yes.", false)]
        public void ChecksBothSpeechEvidenceAndRecordingLength(double? duration, double seconds,
            double? probability, string text, bool uncertain)
        {
            WhisperTranscript transcript = new(null, [new(0, seconds, text, probability)], null, duration);
            Assert.That(transcript.UncertainSegment() is not null, Is.EqualTo(uncertain));
        }

        [Test]
        public void PreservesShortSentencesInContinuousSpeech()
        {
            WhisperTranscript transcript = new("ja", [new(1, 1.6, "見てね", 0.6)],
                [new(1, 1.2, "見"), new(1.2, 1.4, "て"), new(1.4, 1.6, "ね")], 60);
            Assert.That(transcript.UncertainSegment(), Is.Null);
            WhisperTranscript conversation = new("en", [new(1, 1.5, "Ready?", 0.7), new(2, 2.4, "Yes.", 0.7)], null, 60);
            Assert.That(conversation.UncertainSegment(), Is.Null);
        }

        [TestCase(true, null)]
        [TestCase(false, null)]
        [TestCase(true, "fr")]
        public async Task SplitAudioUsesOnlyAcceptedSpeechForLanguageAndTiming(bool hasSpeech, string? requestedLanguage)
        {
            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.UseTestServer();
            await using WebApplication server = builder.Build();
            int requests = 0;
            server.Run(async context =>
            {
                IFormCollection data = await context.Request.ReadFormAsync();
                Assert.That(data["language"].SingleOrDefault(), Is.EqualTo(requestedLanguage));
                switch (++requests)
                {
                    case 1:
                        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                        break;
                    case 2:
                        await context.Response.WriteAsJsonAsync(new WhisperTranscript("en", [new(0, 0.4, "Hi", 0.7)], null, 20));
                        break;
                    case 3:
                        WhisperSegment[] segments = hasSpeech ? [new(0, 0.4, "Да", 0.1)] : [];
                        await context.Response.WriteAsJsonAsync(new WhisperTranscript("ru", segments, null, 20));
                        break;
                    default:
                        throw new InvalidOperationException();
                }
            });
            await server.StartAsync();
            using HttpClient http = server.GetTestClient();
            WhisperClient client = new(http, NullLogger<WhisperClient>.Instance);
            DirectoryInfo temp = Directory.CreateTempSubdirectory("lectory-speech-");
            try
            {
                string input = Path.Join(TestContext.CurrentContext.TestDirectory, "Media", "audio.m4a");
                string path = Path.Join(temp.FullName, "lesson.mp3");
                Assert.That(await WhisperAudioExtractor.ExtractAsync(new(input, "audio/mp4"), path, default), Is.Not.Null);
                List<SubtitleCue> cues = [];
                (string? language, bool uncertain) = await client.TranscribeAsync(new Uri("http://whisper"),
                    new("http://whisper", "large-v3", ""), path, temp, cues, 0, 0, default, requestedLanguage);
                Assert.That(requests, Is.EqualTo(3));
                Assert.That(uncertain, Is.EqualTo(!hasSpeech));
                if (hasSpeech)
                {
                    Assert.That(language, Is.EqualTo(requestedLanguage ?? "ru"));
                    Assert.That(cues.Single().Text, Is.EqualTo("Да"));
                    Assert.That(cues.Single().StartMs, Is.Positive);
                }
                else
                {
                    Assert.That(language, Is.Null);
                    Assert.That(cues, Is.Empty);
                }
            }
            finally
            {
                temp.Delete(recursive: true);
            }
        }
    }
}
