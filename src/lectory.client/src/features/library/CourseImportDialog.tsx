import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { ApiError } from "../../shared/apiRequest";
import {
  courseTransferKey,
  importCardsKey,
  removeCourseImport,
  retryCourseImport,
  previewCourseImport,
  readCourseImport,
  startCourseImport,
} from "./courseTransferApi";
import { libraryQueryKey } from "./libraryApi";
import CourseImportStatus from "./CourseImportStatus";
import CourseImportPreview from "./CourseImportPreview";
import { transferError } from "./transferMessages";

export default function CourseImportDialog({
  user,
  token,
  id,
  onStarted,
  onOpenCourse,
  onNewLink,
  onClose,
}: {
  user: string;
  token: string;
  id: string;
  onStarted: (id: string) => void;
  onOpenCourse: (id: string) => void;
  onNewLink: () => void;
  onClose: () => void;
}) {
  const { t } = useTranslation();
  const titleId = useId();
  const client = useQueryClient();
  const [url, setUrl] = useState("");
  const [confirmRemoval, setConfirmRemoval] = useState(false);
  const preview = useMutation({
    mutationFn: (link: string) => previewCourseImport(link, token),
  });
  const start = useMutation({
    mutationFn: (ticket: string) => startCourseImport(ticket, token),
    onSuccess: ({ id: started }) => onStarted(started),
  });
  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: courseTransferKey(user, id) }),
      client.invalidateQueries({ queryKey: importCardsKey(user) }),
    ]);
  }
  const retry = useMutation({
    mutationFn: () => retryCourseImport(id, token),
    onSuccess: refresh,
  });
  const remove = useMutation({
    mutationFn: () => removeCourseImport(id, token),
    onSuccess: async () => {
      onClose();
      await client.invalidateQueries({ queryKey: importCardsKey(user) });
    },
    onError: () => setConfirmRemoval(false),
  });
  const progress = useQuery({
    queryKey: courseTransferKey(user, id),
    queryFn: ({ signal }) => readCourseImport(id, signal),
    enabled: Boolean(id),
    retry: false,
    refetchInterval: (query) => {
      if (query.state.data?.phase === 0 || query.state.data?.phase === 3) {
        return 2500;
      }
      const error = query.state.error;
      return error instanceof ApiError &&
        (error.status === null || error.status >= 500)
        ? 2500
        : false;
    },
  });
  const courseId = progress.data?.courseId;
  useEffect(() => {
    if (courseId) {
      void client.invalidateQueries({ queryKey: libraryQueryKey(user) });
    }
  }, [client, courseId, user]);

  const busy =
    preview.isPending || start.isPending || retry.isPending || remove.isPending;
  const error =
    remove.error ??
    retry.error ??
    start.error ??
    preview.error ??
    progress.error;
  const failed = progress.data?.phase === 2;
  const removable = failed || progress.data?.phase === 0;

  function submit(event: FormEvent) {
    event.preventDefault();
    if (busy || id) {
      return;
    }
    if (preview.data) {
      start.mutate(preview.data.confirmation);
    } else if (url.trim()) {
      preview.mutate(url.trim());
    }
  }

  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      aria-labelledby={titleId}
      onClose={
        busy
          ? undefined
          : confirmRemoval
            ? () => setConfirmRemoval(false)
            : onClose
      }
    >
      <Box
        component="form"
        onSubmit={submit}
        sx={{ display: "flex", flexDirection: "column", minHeight: 0 }}
      >
        <DialogTitle id={titleId}>
          {t(
            confirmRemoval
              ? "library.transfer.remove"
              : "library.transfer.import",
          )}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2}>
            {error && <Alert severity="error">{transferError(error, t)}</Alert>}
            {confirmRemoval ? (
              <Typography>{t("library.transfer.confirmRemoval")}</Typography>
            ) : id ? (
              <CourseImportStatus status={progress.data} />
            ) : preview.data ? (
              <CourseImportPreview preview={preview.data} />
            ) : (
              <TextField
                autoFocus
                type="url"
                label={t("library.transfer.link")}
                value={url}
                onChange={(event) => setUrl(event.target.value)}
                disabled={busy}
                required
                fullWidth
                slotProps={{ htmlInput: { dir: "ltr", maxLength: 4096 } }}
              />
            )}
          </Stack>
        </DialogContent>
        <DialogActions disableSpacing sx={{ flexWrap: "wrap", gap: 0.5 }}>
          {confirmRemoval ? (
            <>
              <Button
                autoFocus
                onClick={() => setConfirmRemoval(false)}
                disabled={busy}
              >
                {t("common.cancel")}
              </Button>
              <Button
                color="error"
                variant="contained"
                onClick={() => remove.mutate()}
                loading={remove.isPending}
              >
                {t("library.transfer.remove")}
              </Button>
            </>
          ) : (
            <>
              {!id && preview.data ? (
                <Button
                  disabled={busy}
                  onClick={() => {
                    preview.reset();
                    start.reset();
                  }}
                >
                  {t("common.back")}
                </Button>
              ) : (
                <Button onClick={onClose} disabled={busy}>
                  {t(id ? "common.close" : "common.cancel")}
                </Button>
              )}
              {removable && (
                <Button
                  color="error"
                  disabled={busy}
                  onClick={() => {
                    remove.reset();
                    setConfirmRemoval(true);
                  }}
                  sx={{ marginInlineEnd: "auto" }}
                >
                  {t("library.transfer.remove")}
                </Button>
              )}
              {failed &&
                (progress.data?.canRetry ? (
                  <Button
                    variant="contained"
                    onClick={() => retry.mutate()}
                    loading={retry.isPending}
                    disabled={busy}
                  >
                    {t("common.retry")}
                  </Button>
                ) : (
                  <Button
                    variant="contained"
                    onClick={onNewLink}
                    disabled={busy}
                  >
                    {t("library.transfer.newLink")}
                  </Button>
                ))}
              {courseId && (
                <Button
                  variant="contained"
                  onClick={() => onOpenCourse(courseId)}
                >
                  {t("library.transfer.open")}
                </Button>
              )}
              {!id && (
                <Button
                  type="submit"
                  variant="contained"
                  disabled={!url.trim()}
                  loading={busy}
                >
                  {t(
                    preview.data
                      ? "library.transfer.confirm"
                      : "library.transfer.preview",
                  )}
                </Button>
              )}
            </>
          )}
        </DialogActions>
      </Box>
    </Dialog>
  );
}
