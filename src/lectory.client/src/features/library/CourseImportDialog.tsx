import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  LinearProgress,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useId, useState, type FormEvent } from "react";
import type { TFunction } from "i18next";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { ApiError } from "../../shared/apiRequest";
import {
  courseTransferKey,
  type CourseTransferProgress,
  previewCourseImport,
  readCourseImport,
  startCourseImport,
} from "./courseTransferApi";
import { formatBytes } from "./formatBytes";
import { libraryQueryKey } from "./libraryApi";
import { LibraryDescriptionExcerpt } from "./LibraryDescription";

export default function CourseImportDialog({
  user,
  token,
  id,
  onStarted,
  onOpenCourse,
  onClose,
}: {
  user: string;
  token: string;
  id: string;
  onStarted: (id: string) => void;
  onOpenCourse: (id: string) => void;
  onClose: () => void;
}) {
  const { t, i18n } = useTranslation();
  const titleId = useId();
  const client = useQueryClient();
  const [url, setUrl] = useState("");
  const preview = useMutation({
    mutationFn: (link: string) => previewCourseImport(link, token),
  });
  const start = useMutation({
    mutationFn: (ticket: string) => startCourseImport(ticket, token),
    onSuccess: ({ id: started }) => onStarted(started),
  });
  const progress = useQuery({
    queryKey: courseTransferKey(user, id),
    queryFn: ({ signal }) => readCourseImport(id, signal),
    enabled: Boolean(id),
    retry: false,
    refetchInterval: (query) => {
      if (query.state.data?.phase === 0) {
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

  const busy = preview.isPending || start.isPending;
  const error = start.error ?? preview.error ?? progress.error;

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
      onClose={busy ? undefined : onClose}
    >
      <Box
        component="form"
        onSubmit={submit}
        sx={{ display: "flex", flexDirection: "column", minHeight: 0 }}
      >
        <DialogTitle id={titleId}>{t("library.transfer.import")}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2}>
            {error && <Alert severity="error">{transferError(error, t)}</Alert>}
            {id ? (
              importStatus(progress.data, t, i18n.language)
            ) : preview.data ? (
              <Stack spacing={1}>
                <Typography
                  component="h2"
                  variant="h6"
                  dir="auto"
                  sx={{ overflowWrap: "anywhere" }}
                >
                  {preview.data.title}
                </Typography>
                {preview.data.author && (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                    dir="auto"
                    sx={{ overflowWrap: "anywhere" }}
                  >
                    {preview.data.author}
                  </Typography>
                )}
                <Typography variant="body2" color="text.secondary">
                  {t("library.lessonCount", {
                    count: preview.data.lessonCount,
                  })}{" "}
                  · {formatBytes(preview.data.totalBytes, i18n.language)}
                </Typography>
                {preview.data.description && (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                    dir="auto"
                    sx={{ overflowWrap: "anywhere" }}
                  >
                    <LibraryDescriptionExcerpt
                      text={preview.data.description}
                    />
                  </Typography>
                )}
              </Stack>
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
          {courseId && (
            <Button variant="contained" onClick={() => onOpenCourse(courseId)}>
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
        </DialogActions>
      </Box>
    </Dialog>
  );
}

function transferError(error: Error, t: TFunction) {
  if (error instanceof ApiError) {
    switch (error.status) {
      case 410:
        return t("library.transfer.unavailableLink");
      case 422:
        return t("library.transfer.unavailableMedia");
      case 502:
        return t("library.transfer.unreachable");
    }
  }
  return apiErrorMessage(error, t);
}

function importStatus(
  status: CourseTransferProgress | undefined,
  t: TFunction,
  language: string,
) {
  switch (status?.phase) {
    case 1:
      return <Alert severity="success">{t("library.transfer.complete")}</Alert>;
    case 2:
      return <Alert severity="error">{t("library.transfer.failed")}</Alert>;
    case 0:
    case undefined: {
      const total = status?.totalBytes ?? 0;
      const percent =
        total > 0 && status
          ? Math.min(100, Math.floor((100 * status.copiedBytes) / total))
          : 0;
      return (
        <Stack spacing={1}>
          <Typography variant="body2">
            {t("library.transfer.copying")}
          </Typography>
          <LinearProgress
            aria-label={t("library.transfer.copying")}
            variant={total > 0 ? "determinate" : "indeterminate"}
            value={percent}
          />
          {status?.currentItem && (
            <Typography
              variant="body2"
              color="text.secondary"
              noWrap
              title={status.currentItem}
            >
              <bdi>{status.currentItem}</bdi>
            </Typography>
          )}
          {total > 0 && (
            <Typography variant="caption" color="text.secondary">
              {new Intl.NumberFormat(language, { style: "percent" }).format(
                percent / 100,
              )}
            </Typography>
          )}
        </Stack>
      );
    }
  }
}
