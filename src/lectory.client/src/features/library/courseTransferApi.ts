import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

export type CourseTransferPreview = {
  title: string;
  description: string | null;
  author: string | null;
  lessonCount: number;
  blockCount: number;
  totalBytes: number;
  confirmation: string;
};

export type CourseTransferProgress = {
  phase: 0 | 1 | 2;
  copiedBytes: number;
  totalBytes: number;
  courseId: string | null;
  currentItem: string | null;
};

export type ImportCard = {
  id: string;
  progress: CourseTransferProgress & { title: string };
};

const endpoint = "/api/library/transfers";
const post = (token: string, value?: string): RequestInit => ({
  method: "POST",
  headers: {
    "X-CSRF-Token": token,
    "Content-Type": "application/json",
  },
  body: value === undefined ? undefined : JSON.stringify(value),
});

export const courseTransferKey = (user: string, id: string) =>
  libraryQueryKey(user, "course-transfer", id);

export const importCardsKey = (user: string) =>
  libraryQueryKey(user, "imports");

export async function readImportCards(
  signal: AbortSignal,
): Promise<ImportCard[]> {
  return (await fetchApi(endpoint + "/imports", { signal })).json();
}

export async function createCourseImportLink(
  course: string,
  token: string,
): Promise<{ url: string }> {
  return (
    await fetchApi(`${endpoint}/courses/${course}/link`, post(token))
  ).json();
}

export async function previewCourseImport(
  url: string,
  token: string,
): Promise<CourseTransferPreview> {
  return (await fetchApi(`${endpoint}/preview`, post(token, url))).json();
}

export async function startCourseImport(
  confirmation: string,
  token: string,
): Promise<{ id: string }> {
  return (
    await fetchApi(`${endpoint}/imports`, post(token, confirmation))
  ).json();
}

export async function readCourseImport(
  id: string,
  signal: AbortSignal,
): Promise<CourseTransferProgress> {
  return (
    await fetchApi(`${endpoint}/imports/${encodeURIComponent(id)}`, { signal })
  ).json();
}
