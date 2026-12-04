import { Alert, Box, Button } from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { previewUrl, videoUrl, type Lesson } from "./libraryApi";
import { PlaybackRecorder } from "./PlaybackRecorder";
import LessonVideoChrome from "./LessonVideoChrome";
import LessonVideoInfo from "./LessonVideoInfo";
import type { Playback } from "./studyApi";

export default function LessonPlayer({
  lesson,
  user,
  token,
  initial,
  videoRef,
}: {
  lesson: Lesson;
  user: string;
  token: string;
  initial: Playback;
  videoRef: RefObject<HTMLVideoElement | null>;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const [mediaError, setMediaError] = useState(false);
  const [saveError, setSaveError] = useState<Error | null>(null);
  const initialState = useRef(initial);
  const recorder = useRef<PlaybackRecorder | null>(null);
  useEffect(() => {
    const video = videoRef.current;
    if (!video) {
      return;
    }
    let attached = true;
    const capture = new PlaybackRecorder(
      client,
      user,
      lesson.id,
      lesson.categoryId,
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
  }, [client, user, token, lesson.id, lesson.categoryId, videoRef]);
  return (
    <>
      <Box
        sx={{ containerType: "inline-size", containerName: "lesson-player" }}
      >
        <LessonVideoChrome
          info={<LessonVideoInfo lesson={lesson} user={user} />}
        >
          <video
            ref={videoRef}
            slot="media"
            src={videoUrl(lesson.id)}
            poster={previewUrl(lesson)}
            playsInline
            preload="metadata"
            aria-label={lesson.title}
            onError={() => setMediaError(true)}
          />
        </LessonVideoChrome>
      </Box>
      {mediaError && (
        <Alert
          severity="error"
          action={
            <Button
              onClick={() => {
                setMediaError(false);
                videoRef.current?.load();
              }}
            >
              {t("common.retry")}
            </Button>
          }
        >
          {t("library.videoError")}
        </Alert>
      )}
      {saveError && (
        <Alert
          severity="error"
          action={
            <Button onClick={() => void recorder.current?.flush()}>
              {t("common.retry")}
            </Button>
          }
        >
          {t("study.progress")} · {apiErrorMessage(saveError, t)}
        </Alert>
      )}
    </>
  );
}
