import { Alert, Box, Button, Stack } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  libraryQueryKey,
  previewUrl,
  readVideoInfo,
  videoUrl,
  type Lesson,
} from "./libraryApi";
import { PlaybackRecorder } from "./PlaybackRecorder";
import LessonVideoChrome from "./LessonVideoChrome";
import LessonVideoInfo from "./LessonVideoInfo";
import type { Playback } from "./studyApi";
import { subtitleUrl, useLessonSubtitles } from "./subtitleApi";

export default function LessonPlayer({
  lesson,
  user,
  isAdmin,
  token,
  initial,
  videoRef,
}: {
  lesson: Lesson;
  user: string;
  isAdmin: boolean;
  token: string;
  initial: Playback;
  videoRef: RefObject<HTMLVideoElement | null>;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const videoInfo = useQuery({
    queryKey: libraryQueryKey(
      user,
      "video-info",
      lesson.id,
      lesson.updatedAtVersion ?? "",
    ),
    queryFn: ({ signal }) => readVideoInfo(lesson.id, signal),
    staleTime: 300000,
    retry: false,
  });
  const { data: subtitles = [] } = useLessonSubtitles(user, lesson.id);
  const labels = new Map<string, number>();
  const tracks = subtitles.map((track) => {
    const name = `${track.language} · ${track.name}`;
    const occurrence = (labels.get(name) ?? 0) + 1;
    labels.set(name, occurrence);
    return {
      ...track,
      label: occurrence === 1 ? name : `${occurrence}. ${name}`,
    };
  });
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
    <Stack spacing={1}>
      <Box
        sx={{ containerType: "inline-size", containerName: "lesson-player" }}
      >
        <LessonVideoChrome
          hasSubtitles={subtitles.length > 0}
          info={
            <LessonVideoInfo
              info={videoInfo.data}
              loading={videoInfo.isPending}
              error={videoInfo.error}
            />
          }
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
          >
            {tracks.map((track) => (
              <track
                key={`${track.language}/${track.fingerprint}`}
                kind="subtitles"
                srcLang={track.language}
                label={track.label}
                src={subtitleUrl(lesson.id, track)}
              />
            ))}
          </video>
        </LessonVideoChrome>
      </Box>
      {isAdmin && videoInfo.data?.matchesRecommendedFormat === false && (
        <Alert severity="warning">
          {t("study.videoDetails.compatibility")}
        </Alert>
      )}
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
    </Stack>
  );
}
