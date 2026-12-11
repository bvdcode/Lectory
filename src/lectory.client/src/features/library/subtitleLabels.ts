import type { SubtitleTrack } from "./subtitleApi";

function subtitleLanguageName(names: Intl.DisplayNames, language: string) {
  try {
    return names.of(language) ?? language;
  } catch (error) {
    if (error instanceof RangeError) {
      return language;
    }

    throw error;
  }
}

export function labelSubtitleTracks(
  subtitles: SubtitleTrack[],
  locale: string,
) {
  const names = new Intl.DisplayNames(locale, { type: "language" });
  const numbers = new Intl.NumberFormat(locale);
  const labels = new Map<string, number>();
  return subtitles.map((track) => {
    const name = subtitleLanguageName(names, track.language);
    const occurrence = (labels.get(name) ?? 0) + 1;
    labels.set(name, occurrence);
    return {
      ...track,
      label:
        occurrence === 1 ? name : `${name} (${numbers.format(occurrence)})`,
    };
  });
}
