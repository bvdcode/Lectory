import DeleteOutlined from "@mui/icons-material/DeleteOutlined";
import EditOutlined from "@mui/icons-material/EditOutlined";
import { Alert, Box, Button, Stack, Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LessonEditor from "./LessonEditor";
import LibrarySurface, {
  LibraryHeading,
  LibraryLoading,
} from "./LibrarySurface";
import { libraryQueryKey, readLesson, videoUrl } from "./libraryApi";
import { coursePath } from "./libraryRoutes";

export default function LessonPage(account: AccountPage) {
  const { id = "" } = useParams();
  return <LessonViewer key={id} {...account} id={id} />;
}

function LessonViewer({ id, session, user }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [dialog, setDialog] = useState<"edit" | "delete" | null>(null);
  const entry = useQuery({
    queryKey: libraryQueryKey(user.id, "lesson", id),
    queryFn: ({ signal }) => readLesson(id, signal),
    retry: false,
  });
  if (!entry.data) {
    return (
      <LibraryLoading error={entry.error} retry={() => void entry.refetch()} />
    );
  }

  const lesson = entry.data;
  const close = () => setDialog(null);
  const credentials = { userId: user.id, requestToken: session.requestToken };

  return (
    <LibrarySurface>
      <LibraryBreadcrumbs
        current={lesson.title}
        category={{ id: lesson.categoryId, title: lesson.categoryTitle }}
      />
      <LibraryHeading
        title={lesson.title}
        actions={
          user.isAdmin && dialog !== "edit" && (
            <>
              <Button
                variant="outlined"
                startIcon={<EditOutlined />}
                onClick={() => setDialog("edit")}
              >
                {t("library.edit")}
              </Button>
              <Button
                color="error"
                startIcon={<DeleteOutlined />}
                onClick={() => setDialog("delete")}
              >
                {t("library.delete")}
              </Button>
            </>
          )
        }
      />
      {dialog !== "edit" && (
        <Stack spacing={2} sx={{ width: "100%" }}>
          <VideoPlayer
            key={lesson.videoPath ?? lesson.id}
            id={lesson.id}
            title={lesson.title}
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
      )}
      {dialog === "edit" && (
        <LessonEditor
          userId={user.id}
          token={session.requestToken}
          courseId={lesson.categoryId}
          lesson={lesson}
          onClose={close}
          onSaved={close}
        />
      )}
      {dialog === "delete" && (
        <DeleteLibraryItemDialog
          {...credentials}
          item={lesson}
          collection="lessons"
          onClose={close}
          onDeleted={() => void navigate(coursePath(lesson.categoryId))}
        />
      )}
    </LibrarySurface>
  );
}

function VideoPlayer({ id, title }: { id: string; title: string }) {
  const { t } = useTranslation();
  const [hasError, setHasError] = useState(false);
  const [attempt, setAttempt] = useState(0);
  return (
    <>
      <Box
        key={attempt}
        component="video"
        src={videoUrl(id)}
        controls
        playsInline
        preload="metadata"
        aria-label={title}
        onError={() => setHasError(true)}
        sx={{
          display: "block",
          width: "100%",
          aspectRatio: "16 / 9",
          bgcolor: "brand.video",
          borderRadius: 2,
        }}
      />
      {hasError && (
        <Alert
          severity="error"
          action={
            <Button
              color="inherit"
              onClick={() => {
                setHasError(false);
                setAttempt((value) => value + 1);
              }}
            >
              {t("common.retry")}
            </Button>
          }
        >
          {t("library.videoError")}
        </Alert>
      )}
    </>
  );
}
