import { Alert, Box, Button, Stack } from "@mui/material";
import { useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { posterUrl, videoUrl, type Lesson } from "./libraryApi";
import type { Playback } from "./studyApi";
import { useLessonPlayback } from "./useLessonPlayback";
import { useLessonMute } from "./useLessonMute";
import { useLessonMediaFailure } from "./useLessonMediaFailure";
import LessonMediaFailure from "./LessonMediaFailure";

export default function LessonAudioPlayer({
  lesson,
  user,
  isAdmin,
  token,
  initial,
  audioRef,
}: {
  lesson: Lesson;
  user: string;
  isAdmin: boolean;
  token: string;
  initial: Playback;
  audioRef: RefObject<HTMLAudioElement | null>;
}) {
  const { t } = useTranslation();
  const mute = useLessonMute();
  const [missingPreview, setMissingPreview] = useState(false);
  const source = videoUrl(lesson.id);
  const media = useLessonMediaFailure(source, audioRef);
  const terminal = media.failure?.retryable === false;
  const { saveError, retry } = useLessonPlayback(
    user,
    lesson.id,
    lesson.categoryId,
    token,
    initial,
    audioRef,
  );

  return (
    <Stack spacing={1.5}>
      {!missingPreview && !terminal && (
        <Box
          component="img"
          src={posterUrl(lesson)}
          alt=""
          onError={() => setMissingPreview(true)}
          sx={{
            display: "block",
            width: "100%",
            height: { xs: 104, sm: 156 },
            objectFit: "contain",
            borderRadius: 1.5,
            bgcolor: "brand.main",
          }}
        />
      )}
      <Box
        component="audio"
        {...mute}
        ref={audioRef}
        src={source}
        controls
        preload="metadata"
        aria-label={lesson.title}
        sx={{ display: terminal ? "none" : "block", width: "100%" }}
      />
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
          {apiErrorMessage(saveError, t)}
        </Alert>
      )}
    </Stack>
  );
}
