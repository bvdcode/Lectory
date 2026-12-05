import { ApiError, fetchApi } from "../../shared/apiRequest";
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

export type CourseTransferFailure = {
  kind:
    | "Dns"
    | "Connection"
    | "Timeout"
    | "SourceUnavailable"
    | "SourceReserved"
    | "SourceChanged"
    | "SourceHttp"
    | "InvalidResponse"
    | "InvalidRange"
    | "InvalidLength"
    | "InvalidRevision"
    | "EncodedResponse"
    | "Interrupted"
    | "InvalidMedia"
    | "Storage"
    | "Database"
    | "InvalidLink";
  httpStatus: number | null;
};

export class CourseTransferError extends ApiError {
  readonly failure: CourseTransferFailure;

  constructor(status: number | null, failure: CourseTransferFailure) {
    super(status);
    this.failure = failure;
  }
}

export type CourseTransferProgress = {
  phase: 0 | 1 | 2 | 3;
  copiedBytes: number;
  totalBytes: number;
  courseId: string | null;
  currentItem: string | null;
  failure?: CourseTransferFailure | null;
  canRetry?: boolean;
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

async function transferRequest(path: string, init: RequestInit) {
  try {
    return await fetchApi(endpoint + path, init);
  } catch (error) {
    if (
      error instanceof ApiError &&
      error.response?.headers.get("Content-Type")?.includes("application/json")
    ) {
      const failure: CourseTransferFailure | null = await error.response
        .json()
        .catch(() => null);
      if (failure?.kind) {
        throw new CourseTransferError(error.status, failure);
      }
    }
    throw error;
  }
}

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
  return (await transferRequest("/preview", post(token, url))).json();
}

export async function startCourseImport(
  confirmation: string,
  token: string,
): Promise<{ id: string }> {
  return (await transferRequest("/imports", post(token, confirmation))).json();
}

export async function readCourseImport(
  id: string,
  signal: AbortSignal,
): Promise<CourseTransferProgress> {
  return (
    await fetchApi(`${endpoint}/imports/${encodeURIComponent(id)}`, { signal })
  ).json();
}

export const retryCourseImport = (id: string, token: string) =>
  transferRequest(`/imports/${encodeURIComponent(id)}/retry`, post(token));

export const removeCourseImport = (id: string, token: string) =>
  transferRequest(`/imports/${encodeURIComponent(id)}`, {
    method: "DELETE",
    headers: { "X-CSRF-Token": token },
  });
