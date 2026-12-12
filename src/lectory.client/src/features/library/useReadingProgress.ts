import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { PlaybackRecorder } from "./PlaybackRecorder";
import { playbackKey, type Playback } from "./studyApi";
import type { Lesson } from "./libraryApi";

export function useReadingProgress(
  user: string,
  lesson: Lesson | undefined,
  token: string,
  state: Playback | undefined,
  enabled: boolean,
) {
  const client = useQueryClient();
  const recorder = useRef<PlaybackRecorder | null>(null);
  const [error, setError] = useState<Error | null>(null);
  const id = lesson?.id;
  const course = lesson?.categoryId;
  const revision = state?.videoKey;
  const estimatedDuration = state?.readingDurationMs;

  useEffect(() => {
    if (!enabled || !id || !course || !revision || !estimatedDuration) {
      return;
    }
    const initial = client.getQueryData<Playback>(playbackKey(user, id));
    if (!initial || initial.percent === 100) {
      return;
    }

    let active = true;
    const duration = estimatedDuration;
    const capture = new PlaybackRecorder(
      client,
      user,
      id,
      course,
      token,
      initial,
      (next) => {
        if (active) {
          setError(next);
        }
      },
    );
    recorder.current = capture;
    let elapsed = initial.positionMs;
    let previousTime: number | null = null;
    let timer: ReturnType<typeof setInterval> | undefined;

    function sample(immediate = false) {
      if (previousTime !== null) {
        const now = performance.now();
        elapsed = Math.min(duration, elapsed + now - previousTime);
        previousTime = now;
      }
      if (immediate || elapsed >= duration || previousTime !== null) {
        capture.read(
          Math.floor(elapsed),
          duration,
          immediate || elapsed >= duration,
        );
      }
      if (elapsed >= duration) {
        clearInterval(timer);
        timer = undefined;
        previousTime = null;
      }
    }

    function resume() {
      if (document.visibilityState === "visible" && timer === undefined) {
        previousTime = performance.now();
        timer = setInterval(sample, 250);
        sample();
      }
    }

    function pause() {
      sample(true);
      clearInterval(timer);
      timer = undefined;
      previousTime = null;
    }

    function visibilityChanged() {
      if (document.visibilityState === "visible") {
        resume();
      } else {
        pause();
      }
    }

    const flush = () => void capture.flush();
    document.addEventListener("visibilitychange", visibilityChanged);
    window.addEventListener("pagehide", pause);
    window.addEventListener("pageshow", resume);
    window.addEventListener("online", flush);
    resume();
    return () => {
      active = false;
      pause();
      document.removeEventListener("visibilitychange", visibilityChanged);
      window.removeEventListener("pagehide", pause);
      window.removeEventListener("pageshow", resume);
      window.removeEventListener("online", flush);
      recorder.current = null;
    };
  }, [client, user, id, course, token, revision, estimatedDuration, enabled]);

  return { error, retry: () => void recorder.current?.flush() };
}
