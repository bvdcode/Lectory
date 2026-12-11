import { useQuery } from "@tanstack/react-query";
import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

export type SubtitleTrack = {
  language: string;
  fingerprint: string;
  name: string;
  videoKey: string;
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
  await uploadSubtitles(subtitlesPath(lesson), token, "POST", file, language);
}

export async function replaceSubtitleTrack(
  lesson: string,
  token: string,
  track: SubtitleTrack,
  file: File,
) {
  await uploadSubtitles(subtitleTrackPath(lesson, track), token, "PUT", file);
}

export async function deleteSubtitleTrack(
  lesson: string,
  token: string,
  track: SubtitleTrack,
) {
  await fetchApi(subtitleTrackPath(lesson, track), {
    method: "DELETE",
    headers: { "X-CSRF-Token": token },
  });
}

function subtitleTrackPath(lesson: string, track: SubtitleTrack) {
  return `${subtitlesPath(lesson)}/${encodeURIComponent(track.language)}/${encodeURIComponent(track.fingerprint)}?videoKey=${encodeURIComponent(track.videoKey)}`;
}

async function uploadSubtitles(
  url: string,
  token: string,
  method: "POST" | "PUT",
  file: File,
  language?: string,
) {
  const body = new FormData();
  body.set("file", file, file.name.trim());
  if (language !== undefined) {
    body.set("language", language.trim());
  }
  await fetchApi(url, {
    method,
    headers: { "X-CSRF-Token": token },
    body,
  });
}
