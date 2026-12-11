import { Alert, Box, Button, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  libraryQueryKey,
  posterUrl,
  readVideoInfo,
  timelineUrl,
  videoUrl,
  type Lesson,
} from "./libraryApi";
import { useLessonPlayback } from "./useLessonPlayback";
import LessonVideoChrome from "./LessonVideoChrome";
import LessonVideoInfo from "./LessonVideoInfo";
import type { Playback } from "./studyApi";
import { subtitleUrl, useLessonSubtitles } from "./subtitleApi";

function subtitleLanguageName(names: Intl.DisplayNames, language: string) {
  try {
    return names.of(language) ?? language;
  } catch (error) {
    if (error instanceof RangeError) {
      return language;
    }

    throw error;
  }
}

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
  const { t, i18n } = useTranslation();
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
  const locale = i18n.resolvedLanguage ?? i18n.language;
  const names = new Intl.DisplayNames(locale, { type: "language" });
  const numbers = new Intl.NumberFormat(locale);
  const labels = new Map<string, number>();
  const tracks = subtitles.map((track) => {
    const name = subtitleLanguageName(names, track.language);
    const occurrence = (labels.get(name) ?? 0) + 1;
    labels.set(name, occurrence);
    return {
      ...track,
      label:
        occurrence === 1 ? name : `${name} (${numbers.format(occurrence)})`,
    };
  });
  const [mediaError, setMediaError] = useState(false);
  const { saveError, retry } = useLessonPlayback(
    user,
    lesson.id,
    lesson.categoryId,
    token,
    initial,
    videoRef,
  );
  return (
    <Stack spacing={1}>
      <Box
        sx={{ containerType: "inline-size", containerName: "lesson-player" }}
      >
        <LessonVideoChrome
          subtitleLabels={tracks.map((track) => track.label)}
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
            poster={posterUrl(lesson)}
            playsInline
            preload="metadata"
            aria-label={lesson.title}
            onError={() => setMediaError(true)}
          >
            <track
              kind="metadata"
              label="thumbnails"
              src={timelineUrl(lesson)}
              default
            />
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
          action={<Button onClick={retry}>{t("common.retry")}</Button>}
        >
          {t("study.progress")} · {apiErrorMessage(saveError, t)}
        </Alert>
      )}
    </Stack>
  );
}
