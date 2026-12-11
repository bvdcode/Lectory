import { useQuery, type QueryClient } from "@tanstack/react-query";
import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

export type LessonProgress = {
  lastStudiedAt: string;
  lessonId: string;
  courseId: string;
  percent: number;
};
export type Playback = {
  videoKey: string;
  positionMs: number;
  watched: number[];
  percent: number;
};
export type PlaybackUpdate = Omit<Playback, "percent"> & { durationMs: number };
export type LessonNote = {
  id: string;
  text: string;
  atMs: number;
  revision: string;
};
const endpoint = (lessonId: string) => `/api/library/lessons/${lessonId}`;
export const playbackKey = (user: string, id: string) =>
  libraryQueryKey(user, "playback", id);
export const notesKey = (user: string, id: string) =>
  libraryQueryKey(user, "notes", id);
const progressKey = (user: string) => libraryQueryKey(user, "progress");

export async function resetStudyQueries(client: QueryClient, user: string) {
  await Promise.all([
    client.resetQueries({ queryKey: progressKey(user), exact: true }),
    client.resetQueries({ queryKey: libraryQueryKey(user, "playback") }),
  ]);
}

async function read<T>(url: string, signal: AbortSignal): Promise<T> {
  return (await fetchApi(url, { signal })).json();
}
export const readPlayback = (id: string, signal: AbortSignal) =>
  read<Playback>(endpoint(id) + "/playback", signal);
export const readNotes = (id: string, signal: AbortSignal) =>
  read<LessonNote[]>(endpoint(id) + "/notes", signal);
export const markLessonRead = (id: string, token: string) =>
  fetchApi(endpoint(id) + "/read", {
    method: "PUT",
    headers: { "X-CSRF-Token": token },
  });
export function useStudyProgress(user: string) {
  return useQuery({
    queryKey: progressKey(user),
    queryFn: ({ signal }) =>
      read<LessonProgress[]>("/api/library/progress", signal),
    staleTime: 30000,
  });
}
export function countedProgress(percent: number) {
  return percent > 1 ? percent : 0;
}

export function countedCourseProgress(total: number, count: number) {
  return count > 0
    ? countedProgress(Math.min(100, Math.floor(total / count)))
    : 0;
}

export function coursePercent(
  entries: Pick<LessonProgress, "courseId" | "percent">[] | undefined,
  courseId: string,
  count: number,
) {
  const total = (entries ?? [])
    .filter((p) => p.courseId === courseId)
    .reduce((sum, p) => sum + countedProgress(p.percent), 0);
  return countedCourseProgress(total, count);
}
export function updateProgress(
  client: QueryClient,
  user: string,
  entry: LessonProgress,
) {
  client.setQueryData<LessonProgress[]>(progressKey(user), (old) => {
    const previous = old?.find((p) => p.lessonId === entry.lessonId);
    if (
      previous &&
      previous.percent >= entry.percent &&
      previous.courseId === entry.courseId
    ) {
      return old;
    }
    return [...(old ?? []).filter((p) => p.lessonId !== entry.lessonId), entry];
  });
}
const headers = (token: string) => ({
  "X-CSRF-Token": token,
  "Content-Type": "application/json",
});
export async function writePlayback(
  id: string,
  token: string,
  update: PlaybackUpdate,
) {
  const batchSize = 1024;
  for (
    let offset = 0;
    offset < Math.max(1, update.watched.length);
    offset += batchSize
  ) {
    await fetchApi(endpoint(id) + "/playback", {
      method: "PUT",
      headers: headers(token),
      body: JSON.stringify({
        ...update,
        watched: update.watched.slice(offset, offset + batchSize),
      }),
      keepalive: true,
    });
  }
}
export const saveNote = (
  id: string,
  token: string,
  note: Omit<LessonNote, "revision"> & { revision?: string },
) =>
  fetchApi(endpoint(id) + "/notes/" + note.id, {
    method: "PUT",
    headers: headers(token),
    body: JSON.stringify(note),
    keepalive: true,
  });
export const deleteNote = (id: string, token: string, note: LessonNote) =>
  fetchApi(
    endpoint(id) +
      "/notes/" +
      note.id +
      "?revision=" +
      encodeURIComponent(note.revision),
    { method: "DELETE", headers: headers(token), keepalive: true },
  );
