import { fetchApi } from "../../shared/apiRequest";
import { changeAccount } from "../accounts/accountsApi";

export type Course = {
  id: string;
  createdAt: string;
  title: string;
  description: string | null;
  lessonCount: number;
  category: string | null;
  tags: string[] | null;
  authorName: string | null;
  coverVersion: string | null;
  hasSensitiveContent: boolean;
};

export type Lesson = {
  id: string;
  categoryId: string;
  categoryTitle: string;
  courseHasSensitiveContent: boolean;
  hasSensitiveContent: boolean;
  title: string;
  description: string | null;
  videoPath: string | null;
  quizVersion: string | null;
  isText: boolean;
  isAudio: boolean;
  blockId: string | null;
  updatedAtVersion: string | null;
  coverVersion: string | null;
  attachmentCount: number;
};

export type VideoInfo = {
  sizeBytes: number;
  container: string;
  videoCodec: string;
  audioCodecs: string[];
  width: number | null;
  height: number | null;
  durationSeconds: number | null;
  frameRate: number | null;
  matchesRecommendedFormat: boolean;
};

export type Block = { id: string; title: string; position: number };
type CourseShelf = { category: Course; lessons: Lesson[]; blocks: Block[] };
export const previewUrl = (lesson: Lesson) =>
  `/api/library/lessons/${lesson.id}/preview?v=${encodeURIComponent(lesson.coverVersion ? `cover-${lesson.coverVersion}` : (lesson.updatedAtVersion ?? ""))}`;
export const posterUrl = (lesson: Lesson) =>
  previewUrl(lesson) + "&poster=true";

export const timelineUrl = (lesson: Lesson) =>
  `/api/library/lessons/${lesson.id}/timeline.vtt?v=${encodeURIComponent(lesson.updatedAtVersion ?? "")}`;

type LibraryTextInput = {
  title: string;
  description: string;
};

export type CourseInput = LibraryTextInput & {
  authorName: string;
  category: string;
  tags: string[];
  hasSensitiveContent: boolean;
  coverData?: string;
  removeCover?: boolean;
};

export type LessonInput = LibraryTextInput & {
  categoryId: string;
  videoPath: string | null;
  hasSensitiveContent: boolean;
};

const api = "/api/library";
export const libraryApiKey = ["library"];
export const libraryQueryKey = (userId: string, ...scope: string[]) => [
  ...libraryApiKey,
  userId,
  ...scope,
];

export const courseShelfKey = (userId: string, courseId: string) =>
  libraryQueryKey(userId, "category", courseId);

async function read<T>(path: string, signal: AbortSignal): Promise<T> {
  return (await fetchApi(`${api}/${path}`, { signal })).json();
}

export type CatalogEntry = Pick<
  Course,
  | "id"
  | "createdAt"
  | "title"
  | "authorName"
  | "category"
  | "tags"
  | "lessonCount"
>;
export const catalogKey = (user: string) => libraryQueryKey(user, "catalog");
export const readCatalog = (signal: AbortSignal) =>
  read<CatalogEntry[]>("catalog", signal);
export const findCatalogMatches = (query: string, signal: AbortSignal) =>
  read<string[]>(
    `catalog/matches?${new URLSearchParams({ q: query })}`,
    signal,
  );
export function readCourseCards(ids: string[], signal: AbortSignal) {
  const params = new URLSearchParams();
  for (const id of ids) {
    params.append("ids", id);
  }
  return read<Course[]>("catalog/cards?" + params.toString(), signal);
}

export const readCourse = (id: string, signal: AbortSignal) =>
  read<CourseShelf>(`categories/${id}`, signal);

export const readLesson = (id: string, signal: AbortSignal) =>
  read<Lesson>(`lessons/${id}`, signal);

export async function writeLessonCover(
  id: string,
  token: string,
  file: File | null,
) {
  const url = `${api}/lessons/${id}/cover`;
  if (!file) {
    await changeAccount(url, token, "DELETE");
    return;
  }
  const body = new FormData();
  body.append("file", file);
  await fetchApi(url, {
    method: "PUT",
    headers: { "X-CSRF-Token": token },
    body,
  });
}

export const readVideoInfo = (id: string, signal: AbortSignal) =>
  read<VideoInfo>(`lessons/${id}/video-info`, signal);

export type LibrarySearchHit = {
  courseId: string;
  lessonId: string | null;
  noteId: string | null;
  title: string;
  context: string | null;
  match: string | null;
};

export const searchLibrary = (query: string, signal: AbortSignal) =>
  read<LibrarySearchHit[]>(
    `search?${new URLSearchParams({ q: query })}`,
    signal,
  );

export const readAuthorNames = (signal: AbortSignal) =>
  read<string[]>("authors", signal);

export const courseCoverUrl = (course: Course) =>
  course.coverVersion
    ? `${api}/categories/${course.id}/cover?v=${encodeURIComponent(course.coverVersion)}`
    : undefined;

export const videoUrl = (id: string) => `${api}/lessons/${id}/video`;

export async function saveItem(
  collection: "categories" | "lessons",
  token: string,
  input: CourseInput | LessonInput,
  id?: string,
): Promise<{ id: string }> {
  const response = await fetchApi(`${api}/${collection}${id ? `/${id}` : ""}`, {
    method: id ? "PUT" : "POST",
    headers: { "Content-Type": "application/json", "X-CSRF-Token": token },
    body: JSON.stringify(input),
  });
  return response.json();
}

export const deleteItem = (
  collection: "categories" | "lessons",
  id: string,
  token: string,
) =>
  changeAccount(
    `${api}/${collection}/${id}${collection === "categories" ? "?includeLessons=true" : ""}`,
    token,
    "DELETE",
  );
