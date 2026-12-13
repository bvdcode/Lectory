import { Box, Skeleton } from "@mui/material";
import { lazy, Suspense, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import type { Course, Lesson } from "./libraryApi";
import type { Playback } from "./studyApi";
import LessonAudioPlayer from "./LessonAudioPlayer";
import { useLessonMediaSession } from "./useLessonMediaSession";

const LessonPlayer = lazy(() => import("./LessonPlayer"));

export default function LessonMedia({
  lesson,
  course,
  state,
  user,
  token,
  isAdmin,
  videoRef,
  audioRef,
}: {
  lesson: Lesson;
  course?: Course;
  state: Playback;
  user: string;
  token: string;
  isAdmin: boolean;
  videoRef: RefObject<HTMLVideoElement | null>;
  audioRef: RefObject<HTMLAudioElement | null>;
}) {
  const { t } = useTranslation();
  useLessonMediaSession(lesson, course);
  return lesson.isAudio ? (
    <LessonAudioPlayer
      key={state.videoKey}
      lesson={lesson}
      user={user}
      isAdmin={isAdmin}
      token={token}
      initial={state}
      audioRef={audioRef}
    />
  ) : (
    <Box data-lesson-player sx={{ minWidth: 0 }}>
      <Suspense
        fallback={
          <Skeleton
            variant="rounded"
            aria-label={t("common.loading")}
            sx={{
              width: "100%",
              height: "auto",
              aspectRatio: "16 / 9",
            }}
          />
        }
      >
        <LessonPlayer
          key={state.videoKey}
          lesson={lesson}
          user={user}
          isAdmin={isAdmin}
          token={token}
          initial={state}
          videoRef={videoRef}
        />
      </Suspense>
    </Box>
  );
}
