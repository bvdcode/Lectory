import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type RefObject } from "react";
import { PlaybackRecorder } from "./PlaybackRecorder";
import type { Playback } from "./studyApi";

export function useLessonPlayback(
  user: string,
  lessonId: string,
  courseId: string,
  token: string,
  initial: Playback,
  mediaRef: RefObject<HTMLMediaElement | null>,
) {
  const client = useQueryClient();
  const [saveError, setSaveError] = useState<Error | null>(null);
  const initialState = useRef(initial);
  const recorder = useRef<PlaybackRecorder | null>(null);
  useEffect(() => {
    const video = mediaRef.current;
    if (!video) {
      return;
    }
    let attached = true;
    const capture = new PlaybackRecorder(
      client,
      user,
      lessonId,
      courseId,
      token,
      initialState.current,
      (e) => {
        if (attached) {
          setSaveError(e);
        }
      },
    );
    recorder.current = capture;
    const restore = () => capture.restore(video);
    const sample = () => capture.sample(video);
    const flush = () => capture.sample(video, true);
    const hidden = () => {
      if (document.visibilityState === "hidden") {
        flush();
      }
    };
    video.addEventListener("loadedmetadata", restore);
    if (video.readyState >= 1) {
      restore();
    }
    video.addEventListener("timeupdate", sample);
    for (const event of ["pause", "ended", "seeked"]) {
      video.addEventListener(event, flush);
    }
    window.addEventListener("pagehide", flush);
    window.addEventListener("online", flush);
    document.addEventListener("visibilitychange", hidden);
    return () => {
      attached = false;
      flush();
      video.removeEventListener("loadedmetadata", restore);
      video.removeEventListener("timeupdate", sample);
      for (const event of ["pause", "ended", "seeked"]) {
        video.removeEventListener(event, flush);
      }
      window.removeEventListener("pagehide", flush);
      window.removeEventListener("online", flush);
      document.removeEventListener("visibilitychange", hidden);
    };
  }, [client, user, token, lessonId, courseId, mediaRef]);
  return { saveError, retry: () => void recorder.current?.flush() };
}
