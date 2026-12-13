import { Alert, Button, Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import type { PlaybackFailure } from "./useLessonMediaFailure";

export default function LessonMediaFailure({
  failure,
  videoPath,
  onRetry,
}: {
  failure: PlaybackFailure;
  videoPath: string | null;
  onRetry: () => void;
}) {
  const { t } = useTranslation();
  const request = failure.requestError;
  const reason = request?.response?.headers.get("X-Lectory-Media-Error");
  const fileUnavailable =
    request?.status === 404 &&
    reason !== "LessonMissing" &&
    reason !== "MediaNotAttached";

  function message() {
    if (request?.status === 404) {
      const label =
        reason === "LessonMissing"
          ? t("library.mediaErrors.lessonMissing")
          : reason === "MediaNotAttached"
            ? t("library.mediaErrors.notAttached")
            : t("library.mediaErrors.fileUnavailable");
      return t("errors.http", { reason: label, status: request.status });
    }
    if (request?.status === 416) {
      return t("errors.http", {
        reason: t("library.mediaErrors.badRange"),
        status: request.status,
      });
    }
    if (request) {
      return apiErrorMessage(request, t);
    }
    switch (failure.browserCode) {
      case MediaError.MEDIA_ERR_NETWORK:
        return t("library.mediaErrors.interrupted");
      case MediaError.MEDIA_ERR_DECODE:
        return t("library.mediaErrors.decode");
      default:
        return t("library.mediaErrors.unsupported");
    }
  }

  return (
    <Alert
      severity="error"
      action={
        failure.retryable ? (
          <Button onClick={onRetry}>{t("common.retry")}</Button>
        ) : undefined
      }
      sx={{ "& .MuiAlert-message": { minWidth: 0, overflowWrap: "anywhere" } }}
    >
      <Stack spacing={0.5}>
        <Typography variant="body2">{message()}</Typography>
        {fileUnavailable && videoPath && (
          <>
            <Typography variant="body2">
              {t("library.mediaErrors.restoreFile")}
            </Typography>
            <Typography
              variant="body2"
              component="div"
              sx={{ fontFamily: "monospace" }}
            >
              <bdi>{videoPath}</bdi>
            </Typography>
          </>
        )}
      </Stack>
    </Alert>
  );
}
