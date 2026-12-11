import QuizEditor from "./QuizEditor";
import QuizRunner from "./QuizRunner";
import { quizPath } from "./quizApi";
import { Box, Skeleton, Stack } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { lazy, Suspense, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import usePageTitle from "../../shared/usePageTitle";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryDescription from "./LibraryDescription";
import { nextCourseLesson } from "./courseLessonOrder";
import LessonEditor from "./LessonEditor";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import {
  courseShelfKey,
  libraryQueryKey,
  posterUrl,
  readCourse,
  readLesson,
} from "./libraryApi";
import { coursePath, libraryPath } from "./libraryRoutes";
import { useLibraryEditMode } from "./libraryEditMode";
import {
  countedProgress,
  playbackKey,
  readPlayback,
  useStudyProgress,
} from "./studyApi";
import LessonNotes from "./LessonNotes";
import LessonHeading from "./LessonHeading";
import LessonAttachmentEditor from "./LessonAttachmentEditor";
import LessonAttachments from "./LessonAttachments";
import { useLessonAttachments } from "./attachmentApi";
import ContentWarning from "./ContentWarning";
import { hasCourseConfirmation } from "./courseContentWarning";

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
  const { editSession } = useLibraryEditMode();
  const [editorSession, setEditorSession] = useState<symbol | null>(null);
  const editing = editSession !== null && editSession === editorSession;
  const closeEditor = () => setEditorSession(null);
  const [deleting, setDeleting] = useState(false);
  const [opened, setOpened] = useState(false);
  const entry = useQuery({
    queryKey: libraryQueryKey(user.id, "lesson", id),
    queryFn: ({ signal }) => readLesson(id, signal),
    retry: false,
  });
  const lesson = entry.data;
  usePageTitle(lesson?.title, lesson?.categoryTitle);
  const courseId = lesson?.categoryId ?? "";
  const locked =
    lesson &&
    !opened &&
    (lesson.courseHasSensitiveContent || lesson.hasSensitiveContent) &&
    !hasCourseConfirmation(user, courseId);
  const files = useLessonAttachments(user.id, id, Boolean(lesson && !locked));
  const snapshot = useQuery({
    queryKey: playbackKey(user.id, lesson?.id ?? id),
    queryFn: ({ signal }) => readPlayback(id, signal),
    enabled: !!lesson && !locked && !lesson.quizVersion,
  });
  const progress = useStudyProgress(user.id);
  const percent = countedProgress(
    Math.max(
      snapshot.data?.percent ?? 0,
      progress.data?.find((entry) => entry.lessonId === id)?.percent ?? 0,
    ),
  );
  const shelf = useQuery({
    queryKey: courseShelfKey(user.id, courseId),
    queryFn: ({ signal }) => readCourse(courseId, signal),
    enabled: Boolean(courseId) && !locked && !editing,
  });
  if (lesson && locked) {
    return (
      <LibrarySurface>
        <LessonHeading lesson={lesson} percent={0} />
        <ContentWarning
          courseId={courseId}
          userId={user.id}
          token={session.requestToken}
          action={t("library.contentWarning.openLesson")}
          onContinue={() => setOpened(true)}
          player={!lesson.quizVersion}
          backTo={
            lesson.courseHasSensitiveContent
              ? libraryPath
              : coursePath(courseId)
          }
        >
          <Box
            sx={{
              height: "100%",
              bgcolor: "brand.main",
              backgroundImage: lesson.quizVersion
                ? undefined
                : `url("${posterUrl(lesson)}")`,
              backgroundSize: "contain",
              backgroundPosition: "center",
              backgroundRepeat: "no-repeat",
              filter: "blur(1rem)",
            }}
          />
        </ContentWarning>
        {lesson.description && (
          <LibraryDescription text={lesson.description} hideImages />
        )}
      </LibrarySurface>
    );
  }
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
  const attachments = (
    <LessonAttachments
      user={user.id}
      lesson={id}
      files={files.data}
      error={files.error}
      retry={() => void files.refetch()}
    />
  );
  const hasDetails = Boolean(
    lesson.description || files.data?.length || files.error,
  );
  const next = shelf.data
    ? nextCourseLesson(id, shelf.data.lessons, shelf.data.blocks)
    : undefined;
  return (
    <LibrarySurface>
      <LessonHeading
        lesson={lesson}
        next={editing ? undefined : next}
        percent={percent}
        onEdit={
          editSession && !editing
            ? () => setEditorSession(editSession)
            : undefined
        }
      />
      {lesson.quizVersion ? (
        editing ? (
          <QuizEditor
            lesson={lesson}
            attachments={
              <LessonAttachmentEditor
                user={user.id}
                lesson={id}
                token={session.requestToken}
              />
            }
            course={lesson.categoryId}
            token={session.requestToken}
            close={closeEditor}
            saved={() => {
              void client.invalidateQueries({
                queryKey: libraryQueryKey(user.id),
              });
              closeEditor();
            }}
            onDelete={() => setDeleting(true)}
          />
        ) : (
          <>
            <QuizRunner
              key={lesson.quizVersion}
              base={quizPath(id, lesson.quizVersion)}
              user={user.id}
              id={id}
              course={lesson.categoryId}
              token={session.requestToken}
            />
            {attachments}
          </>
        )
      ) : editing ? (
        <LessonEditor
          userId={user.id}
          token={session.requestToken}
          courseId={lesson.categoryId}
          lesson={lesson}
          onClose={closeEditor}
          onSaved={closeEditor}
          onDelete={() => setDeleting(true)}
        />
      ) : (
        state && (
          <Stack spacing={{ xs: 2, md: 3 }} sx={{ minWidth: 0 }}>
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
                  user={user.id}
                  isAdmin={user.isAdmin}
                  token={session.requestToken}
                  initial={state}
                  videoRef={videoRef}
                />
              </Suspense>
            </Box>
            <Box data-lesson-notes sx={{ minWidth: 0 }}>
              <LessonNotes
                user={user.id}
                lesson={lesson.id}
                token={session.requestToken}
                videoRef={videoRef}
              />
            </Box>
            {hasDetails && (
              <Stack spacing={1.5} sx={{ minWidth: 0 }}>
                {attachments}
                {lesson.description && (
                  <LibraryDescription text={lesson.description} />
                )}
              </Stack>
            )}
          </Stack>
        )
      )}
      {editing && deleting && (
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
