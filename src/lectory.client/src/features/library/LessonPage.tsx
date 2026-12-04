import QuizEditor from "./QuizEditor";
import QuizRunner from "./QuizRunner";
import { quizPath } from "./quizApi";
import ArrowForwardRounded from "@mui/icons-material/ArrowForwardRounded";
import { Box, Button, Skeleton, Stack, Tooltip } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { lazy, Suspense, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LibraryDescription from "./LibraryDescription";
import LibraryTitle from "./LibraryTitle";
import { nextCourseLesson } from "./courseLessonOrder";
import LessonEditor from "./LessonEditor";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import {
  courseShelfKey,
  libraryQueryKey,
  readCourse,
  readLesson,
} from "./libraryApi";
import { coursePath, lessonPath } from "./libraryRoutes";
import { playbackKey, readPlayback, useStudyProgress } from "./studyApi";
import LessonNotes from "./LessonNotes";
import StudyStatus from "./StudyStatus";

const LessonPlayer = lazy(() => import("./LessonPlayer"));

export default function LessonPage(account: AccountPage) {
  const { id = "" } = useParams();
  return <LessonViewer key={id} {...account} id={id} />;
}
function LessonViewer({ id, user, session }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const navigate = useNavigate();
  const videoRef = useRef<HTMLVideoElement>(null);
  const [editing, setEditing] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const entry = useQuery({
    queryKey: libraryQueryKey(user.id, "lesson", id),
    queryFn: ({ signal }) => readLesson(id, signal),
    retry: false,
  });
  const lesson = entry.data;
  const snapshot = useQuery({
    queryKey: playbackKey(user.id, lesson?.id ?? id),
    queryFn: ({ signal }) => readPlayback(id, signal),
    enabled: !!lesson && !lesson.quizVersion,
  });
  const progress = useStudyProgress(user.id);
  const percent = Math.max(
    snapshot.data?.percent ?? 0,
    progress.data?.find((entry) => entry.lessonId === id)?.percent ?? 0,
  );
  const courseId = lesson?.categoryId ?? "";
  const shelf = useQuery({
    queryKey: courseShelfKey(user.id, courseId),
    queryFn: ({ signal }) => readCourse(courseId, signal),
    enabled: Boolean(courseId) && !editing,
  });
  if (!lesson || (!lesson.quizVersion && !snapshot.data)) {
    return (
      <LibraryLoading
        error={entry.error ?? snapshot.error ?? undefined}
        retry={() => {
          void entry.refetch();
          void snapshot.refetch();
        }}
      />
    );
  }
  const state = snapshot.data;
  const next = shelf.data
    ? nextCourseLesson(id, shelf.data.lessons, shelf.data.blocks)
    : undefined;
  return (
    <LibrarySurface>
      <LibraryBreadcrumbs
        current={lesson.title}
        category={{ id: lesson.categoryId, title: lesson.categoryTitle }}
      />
      <Stack
        direction="row"
        spacing={1}
        sx={{ alignItems: "center", justifyContent: "space-between" }}
      >
        <LibraryTitle
          title={lesson.title}
          variant="h4"
          edit={
            user.isAdmin && !editing
              ? {
                  label: t("library.editLesson"),
                  onClick: () => setEditing(true),
                }
              : undefined
          }
        />
        <Stack
          direction="row"
          spacing={1.5}
          sx={{ alignItems: "center", flexShrink: 0 }}
        >
          {percent > 0 && <StudyStatus percent={percent} compact />}
          {next && !editing && (
            <Tooltip title={next.title}>
              <Button
                component={Link}
                to={lessonPath(next.id)}
                aria-label={t("library.nextLesson")}
                size="small"
                variant={percent === 100 ? "contained" : "outlined"}
                sx={{ minWidth: { xs: 36, sm: 64 }, gap: 0.75 }}
              >
                <Box
                  component="span"
                  sx={{ display: { xs: "none", sm: "inline" } }}
                >
                  {t("library.nextLesson")}
                </Box>
                <ArrowForwardRounded
                  fontSize="small"
                  sx={(theme) => ({
                    transform:
                      theme.direction === "rtl" ? "scaleX(-1)" : undefined,
                  })}
                />
              </Button>
            </Tooltip>
          )}
        </Stack>
      </Stack>
      {lesson.quizVersion ? (
        editing ? (
          <QuizEditor
            lesson={lesson}
            course={lesson.categoryId}
            token={session.requestToken}
            close={() => setEditing(false)}
            saved={() => {
              void client.invalidateQueries({
                queryKey: libraryQueryKey(user.id),
              });
              setEditing(false);
            }}
            onDelete={() => setDeleting(true)}
          />
        ) : (
          <QuizRunner
            key={lesson.quizVersion}
            base={quizPath(id, lesson.quizVersion)}
            user={user.id}
            id={id}
            course={lesson.categoryId}
            token={session.requestToken}
          />
        )
      ) : editing ? (
        <LessonEditor
          userId={user.id}
          token={session.requestToken}
          courseId={lesson.categoryId}
          lesson={lesson}
          onClose={() => setEditing(false)}
          onSaved={() => setEditing(false)}
          onDelete={() => setDeleting(true)}
        />
      ) : (
        state && (
          <Box
            sx={(theme) => ({
              display: "grid",
              gridTemplateColumns: {
                xs: "minmax(0,1fr)",
                md: "minmax(0,2.15fr) minmax(0,1fr)",
              },
              gridTemplateAreas: {
                xs: '"player" "notes" "description"',
                md: '"player notes" "description notes"',
              },
              gridTemplateRows: { md: "auto 1fr" },
              alignItems: "start",
              gap: { xs: 2, md: 3 },
              [`@media (min-width: ${theme.breakpoints.values.lg}px) and (min-height: 56rem)`]:
                {
                  gridTemplateAreas: lesson.description
                    ? '"player player" "description notes"'
                    : '"player player" "notes notes"',
                  "& > [data-lesson-player], & > [data-standalone-notes]": {
                    width: "100%",
                    maxWidth: "56rem",
                    justifySelf: "center",
                  },
                },
            })}
          >
            <Box data-lesson-player sx={{ gridArea: "player", minWidth: 0 }}>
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
                  user={user.id}
                  token={session.requestToken}
                  initial={state}
                  videoRef={videoRef}
                />
              </Suspense>
            </Box>
            <Box
              data-standalone-notes={!lesson.description ? "" : undefined}
              sx={{ gridArea: "notes", minWidth: 0 }}
            >
              <LessonNotes
                user={user.id}
                lesson={lesson.id}
                token={session.requestToken}
                videoRef={videoRef}
              />
            </Box>
            {lesson.description && (
              <Box sx={{ gridArea: "description", minWidth: 0 }}>
                <LibraryDescription text={lesson.description} />
              </Box>
            )}
          </Box>
        )
      )}
      {deleting && (
        <DeleteLibraryItemDialog
          userId={user.id}
          requestToken={session.requestToken}
          item={lesson}
          collection="lessons"
          onClose={() => setDeleting(false)}
          onDeleted={() => void navigate(coursePath(lesson.categoryId))}
        />
      )}
    </LibrarySurface>
  );
}
