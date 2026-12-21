// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models;
using Lectory.Server.Services;
using NUnit.Framework;

namespace Lectory.Tests
{
    public class WhisperSubtitleCueTests
    {
        [Test]
        public void SplitsLongSpeechUsingWordTimingsAndPreservesTheText()
        {
            string[] words = "На экране видны микропузырьки контрастного вещества и красные кровяные тельца примерно одинакового диаметра".Split(' ');
            WhisperWord[] timings = words
                .Select((word, index) => new WhisperWord(index * 0.6, (index + 1) * 0.6, " " + word))
                .ToArray();
            WhisperTranscript transcript = new("ru", [new(0, 7.8, string.Join(' ', words))], timings);

            SubtitleCue[] cues = WhisperSubtitleCues.Create(transcript, 12_000).ToArray();

            Assert.That(cues, Has.Length.GreaterThan(1));
            Assert.That(cues[0].StartMs, Is.EqualTo(12_000));
            Assert.That(string.Join(' ', cues.Select(cue => cue.Text.Replace('\n', ' '))), Is.EqualTo(string.Join(' ', words)));
            Assert.That(cues.All(cue => cue.EndMs - cue.StartMs <= 5_500), Is.True);
            Assert.That(cues.All(cue => cue.Text.Split('\n') is { Length: <= 2 } lines && lines.All(line => line.Length <= 42)), Is.True);
            Assert.That(cues.Zip(cues.Skip(1), (left, right) => left.EndMs <= right.StartMs), Is.All.True);
        }

        [Test]
        public void PreservesPunctuationAndBreaksAtAPause()
        {
            WhisperTranscript transcript = new("ru", [new(0, 4, "Это КТ. Это — МРТ.")],
                [new(0, 0.2, "Это"), new(0.2, 1.4, "КТ"), new(1.4, 1.4, "."),
                 new(3, 3.3, "Это"), new(3.3, 3.4, "—"), new(3.4, 4, "МРТ.")]);

            SubtitleCue[] cues = WhisperSubtitleCues.Create(transcript, 0).ToArray();

            Assert.That(cues, Is.EqualTo(new[]
            {
                new SubtitleCue(0, 1_401, "Это КТ."),
                new SubtitleCue(3_000, 4_000, "Это — МРТ."),
            }));
        }

        [Test]
        public void RetainsTheSegmentWhenTheEndpointProvidesOnlySegmentTiming()
        {
            WhisperTranscript transcript = new("ja", [new(1, 3, "講義の最初。")], null);

            Assert.That(WhisperSubtitleCues.Create(transcript, 500), Is.EqualTo(new[] { new SubtitleCue(1_500, 3_500, "講義の最初。") }));
        }

        [Test]
        public void ClipsCaptionsAtTheBeginningOfTheLesson()
        {
            WhisperTranscript transcript = new("en", [new(0, 0.02, "Before"), new(0.03, 0.5, "Start")], null);

            Assert.That(WhisperSubtitleCues.Create(transcript, -40), Is.EqualTo(new[] { new SubtitleCue(0, 460, "Start") }));
        }

        [Test]
        public void CapsOverlongWordAlignmentWithoutRemovingTheWord()
        {
            WhisperTranscript transcript = new("ru", [new(2.7, 14, "Мы говорим, что")],
                [new(2.7, 3.18, " Мы"), new(3.18, 13.4, " говорим,"), new(13.4, 14, " что")]);

            Assert.That(WhisperSubtitleCues.Create(transcript, 0), Is.EqualTo(new[]
            {
                new SubtitleCue(2_700, 6_180, "Мы говорим,"),
                new SubtitleCue(13_400, 14_000, "что"),
            }));
        }
    }
}
