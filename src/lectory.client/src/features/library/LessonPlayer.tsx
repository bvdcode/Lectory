import { Alert, Box, Button, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import type { RefObject } from "react";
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
import { useLessonMute } from "./useLessonMute";
import { useLessonMediaFailure } from "./useLessonMediaFailure";
import LessonMediaFailure from "./LessonMediaFailure";
import LessonVideoChrome from "./LessonVideoChrome";
import LessonVideoInfo from "./LessonVideoInfo";
import type { Playback } from "./studyApi";
import { subtitleUrl, useLessonSubtitles } from "./subtitleApi";
import { labelSubtitleTracks } from "./subtitleLabels";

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
  const mute = useLessonMute();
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
  const tracks = labelSubtitleTracks(subtitles, locale);
  const source = videoUrl(lesson.id);
  const media = useLessonMediaFailure(source, videoRef);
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
        hidden={media.failure?.retryable === false}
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
            {...mute}
            ref={videoRef}
            slot="media"
            src={source}
            poster={posterUrl(lesson)}
            playsInline
            preload="metadata"
            aria-label={lesson.title}
            onContextMenu={(event) => event.preventDefault()}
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
      {media.failure && (
        <LessonMediaFailure
          failure={media.failure}
          videoPath={isAdmin ? lesson.videoPath : null}
          onRetry={media.retry}
        />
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
