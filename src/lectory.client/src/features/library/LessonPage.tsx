import QuizEditor from "./QuizEditor";
import QuizRunner from "./QuizRunner";
import { quizPath } from "./quizApi";
import EditOutlined from "@mui/icons-material/EditOutlined";
import { Box, IconButton, Stack, Tooltip, Typography } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LessonEditor from "./LessonEditor";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import { libraryQueryKey, readLesson } from "./libraryApi";
import { coursePath } from "./libraryRoutes";
import { playbackKey, readPlayback, useStudyProgress } from "./studyApi";
import LessonPlayer from "./LessonPlayer";
import LessonNotes from "./LessonNotes";
import StudyStatus from "./StudyStatus";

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
  return (
    <LibrarySurface>
      <LibraryBreadcrumbs
        current={lesson.title}
        category={{ id: lesson.categoryId, title: lesson.categoryTitle }}
      />
      <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
        <Stack sx={{ minWidth: 0, flex: 1 }} spacing={0.25}>
          <Typography
            component="h1"
            variant="h4"
            sx={{ fontWeight: 700, overflowWrap: "anywhere" }}
          >
            <bdi>{lesson.title}</bdi>
          </Typography>
          <StudyStatus
            percent={Math.max(
              state?.percent ?? 0,
              progress.data?.find((x) => x.lessonId === lesson.id)?.percent ??
                0,
            )}
          />
        </Stack>
        {user.isAdmin && !editing && (
          <Tooltip title={t("library.editLesson")}>
            <IconButton
              aria-label={t("library.editLesson")}
              onClick={() => setEditing(true)}
            >
              <EditOutlined fontSize="small" />
            </IconButton>
          </Tooltip>
        )}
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
            sx={{
              display: "grid",
              gridTemplateColumns: {
                xs: "minmax(0,1fr)",
                md: "minmax(0,2.15fr) minmax(0,1fr)",
              },
              alignItems: "start",
              gap: { xs: 2, md: 3 },
            }}
          >
            <Stack spacing={1.5}>
              <LessonPlayer
                key={state.videoKey}
                lesson={lesson}
                user={user.id}
                token={session.requestToken}
                initial={state}
                videoRef={videoRef}
              />
              {lesson.description && (
                <Typography
                  color="text.secondary"
                  sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}
                >
                  {lesson.description}
                </Typography>
              )}
            </Stack>
            <LessonNotes
              user={user.id}
              lesson={lesson.id}
              token={session.requestToken}
              videoRef={videoRef}
            />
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
