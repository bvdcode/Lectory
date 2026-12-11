import { useQuery } from "@tanstack/react-query";
import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

export type SubtitleTrack = {
  language: string;
  fingerprint: string;
  name: string;
};

const subtitlesPath = (lesson: string) =>
  `/api/library/lessons/${lesson}/subtitles`;

export const subtitleKey = (user: string, lesson: string) =>
  libraryQueryKey(user, "subtitles", lesson);

export function subtitleUrl(lesson: string, track: SubtitleTrack) {
  return `${subtitlesPath(lesson)}/${encodeURIComponent(track.language)}/${track.fingerprint}.vtt`;
}

export function useLessonSubtitles(
  user: string,
  lesson: string,
  enabled = true,
) {
  return useQuery({
    queryKey: subtitleKey(user, lesson),
    queryFn: async ({ signal }): Promise<SubtitleTrack[]> =>
      (await fetchApi(subtitlesPath(lesson), { signal })).json(),
    enabled,
    retry: false,
  });
}

export async function importSubtitles(
  lesson: string,
  token: string,
  language: string,
  file: File,
) {
  const body = new FormData();
  body.set("file", file, file.name.trim());
  body.set("language", language.trim());
  await fetchApi(subtitlesPath(lesson), {
    method: "POST",
    headers: { "X-CSRF-Token": token },
    body,
  });
}
