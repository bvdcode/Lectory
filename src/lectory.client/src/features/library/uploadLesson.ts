import { ApiError, fetchApi } from "../../shared/apiRequest";
import { uploadDraft } from "./uploadDraft";

export const videoAccept = ".mp4,.m4v,.webm,.ogv,.m4a";
const chunkBytes = 8 * 1024 * 1024;

export function validVideo(file: File) {
  return (
    file.size > 0 &&
    videoAccept.split(",").some((ext) => file.name.toLowerCase().endsWith(ext))
  );
}

export async function videoUploadRejection(error: Error) {
  if (!(error instanceof ApiError) || error.status !== 422) {
    return null;
  }
  const body: { reason?: string } | null =
    (await error.response?.json().catch(() => null)) ?? null;
  switch (body?.reason) {
    case "ContainerMismatch":
      return "library.videoContainerMismatch";
    case "MissingVideoTrack":
      return "library.videoMissingTrack";
    case "InvalidAudioTracks":
      return "library.invalidAudioTracks";
    default:
      return "library.videoUnreadable";
  }
}

async function position(response: Response, size: number): Promise<number> {
  const data = await response.json();
  if (
    !Number.isSafeInteger(data.offset) ||
    data.offset < 0 ||
    data.offset > size
  ) {
    throw new Error("Invalid upload offset");
  }
  return data.offset;
}

type Upload = {
  file: File;
  courseId: string;
  userId: string;
  token: string;
  title: string;
  description: string;
  hasSensitiveContent: boolean;
  lessonId?: string;
  previousPath?: string | null;
  signal: AbortSignal;
  onProgress: (offset: number) => void;
};

export async function uploadLesson(input: Upload): Promise<string> {
  const { file, courseId, userId, token, signal, onProgress } = input;
  const key = JSON.stringify([
    userId,
    courseId,
    input.lessonId,
    file.name,
    file.size,
    file.lastModified,
  ]);
  const id = await uploadDraft(key);
  const extension = file.name.split(".").at(-1)?.toLowerCase();
  const url = `/api/library/categories/${courseId}/uploads/${id}/${file.size}/${extension}`;
  const headers = { "X-CSRF-Token": token };
  let failures = 0;
  for (;;) {
    signal.throwIfAborted();
    try {
      let offset = await position(await fetchApi(url, { signal }), file.size);
      onProgress(offset);
      while (offset < file.size) {
        const end = Math.min(offset + chunkBytes, file.size);
        const response = await fetchApi(`${url}?offset=${offset}`, {
          method: "PUT",
          headers: { ...headers, "Content-Type": "application/octet-stream" },
          body: file.slice(offset, end),
          signal,
        });
        offset = await position(response, file.size);
        if (offset !== end) {
          throw new Error("Unexpected upload offset");
        }
        onProgress(offset);
        failures = 0;
      }
      await fetchApi(url, {
        method: "POST",
        headers: { ...headers, "Content-Type": "application/json" },
        body: JSON.stringify({
          title: input.title.trim(),
          description: input.description.trim(),
          hasSensitiveContent: input.hasSensitiveContent,
          lessonId: input.lessonId,
          previousPath: input.previousPath,
        }),
        signal,
      });
      await uploadDraft(key, id);
      return input.lessonId ?? id;
    } catch (error) {
      if (
        !(error instanceof ApiError) ||
        (error.status !== null && error.status !== 409 && error.status < 500) ||
        failures >= 3
      ) {
        throw error;
      }
      await new Promise<void>((resolve) =>
        setTimeout(resolve, 500 * 2 ** failures),
      );
      failures++;
    }
  }
}
