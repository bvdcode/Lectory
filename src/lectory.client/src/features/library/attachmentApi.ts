import { useQuery, type QueryClient } from "@tanstack/react-query";
import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

export type LessonAttachment = {
  id: string;
  name: string;
  sizeBytes: number;
  canPreview: boolean;
};

const attachmentsPath = (lesson: string) =>
  `/api/library/lessons/${lesson}/attachments`;

export const attachmentUrl = (lesson: string, id: string) =>
  `${attachmentsPath(lesson)}/${id}`;

export const attachmentPreviewUrl = (lesson: string, id: string) =>
  attachmentUrl(lesson, id) + "/preview";

export async function readAttachmentText(
  lesson: string,
  id: string,
  signal: AbortSignal,
) {
  return (await fetchApi(attachmentUrl(lesson, id), { signal })).text();
}

export const attachmentKey = (user: string, lesson: string) =>
  libraryQueryKey(user, "attachments", lesson);

export function refreshAttachmentViews(
  client: QueryClient,
  user: string,
  lesson: string,
) {
  return Promise.all(
    [
      attachmentKey(user, lesson),
      libraryQueryKey(user, "lesson", lesson),
      libraryQueryKey(user, "category"),
      libraryQueryKey(user, "courseCards"),
    ].map((queryKey) => client.invalidateQueries({ queryKey })),
  );
}

export function useLessonAttachments(
  user: string,
  lesson: string,
  enabled = true,
) {
  return useQuery({
    queryKey: attachmentKey(user, lesson),
    enabled,
    queryFn: async ({ signal }): Promise<LessonAttachment[]> =>
      (await fetchApi(attachmentsPath(lesson), { signal })).json(),
  });
}

export async function uploadAttachment(
  lesson: string,
  id: string,
  token: string,
  file: File,
) {
  const body = new FormData();
  body.set("file", file, file.name.trim());
  await fetchApi(attachmentUrl(lesson, id), {
    method: "PUT",
    headers: { "X-CSRF-Token": token },
    body,
  });
}

export async function deleteAttachment(
  lesson: string,
  id: string,
  token: string,
) {
  await fetchApi(attachmentUrl(lesson, id), {
    method: "DELETE",
    headers: { "X-CSRF-Token": token },
  });
}
