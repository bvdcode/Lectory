import { Alert, LinearProgress, Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import type { CourseTransferProgress } from "./courseTransferApi";
import { formatBytes } from "./formatBytes";
import { courseImportStatusLabel, describeFailure } from "./transferMessages";

export default function CourseImportStatus({
  status,
}: {
  status?: CourseTransferProgress;
}) {
  const { t, i18n } = useTranslation();
  const phase = status?.phase ?? 0;
  const total = status?.totalBytes ?? 0;
  const copied = status?.copiedBytes ?? 0;
  const bytes = t("library.transfer.bytesCopied", {
    copied: formatBytes(copied, i18n.language),
    total: formatBytes(total, i18n.language),
  });
  if (phase === 1 || phase === 3) {
    return (
      <Alert severity={phase === 1 ? "success" : "info"}>
        {t(courseImportStatusLabel[phase])}
      </Alert>
    );
  }
  if (phase === 2) {
    return (
      <Stack spacing={1}>
        <Alert severity="error">
          {status?.failure
            ? describeFailure(status.failure, t)
            : t("library.transfer.legacyFailure")}
        </Alert>
        {!status?.canRetry && (
          <Typography variant="body2">
            {t("library.transfer.retryWithNewLink")}
          </Typography>
        )}
        {status?.currentItem && (
          <Typography variant="body2" sx={{ overflowWrap: "anywhere" }}>
            {t("library.transfer.lastItem", { name: status.currentItem })}
          </Typography>
        )}
        {total > 0 && (
          <Typography variant="caption" color="text.secondary">
            {bytes}
          </Typography>
        )}
      </Stack>
    );
  }
  return (
    <Stack spacing={1}>
      <Typography variant="body2">{t("library.transfer.copying")}</Typography>
      <LinearProgress
        aria-label={t("library.transfer.copying")}
        variant={total > 0 ? "determinate" : "indeterminate"}
        value={
          total > 0 ? Math.min(100, Math.floor((100 * copied) / total)) : 0
        }
      />
      {status?.currentItem && (
        <Typography
          variant="body2"
          color="text.secondary"
          dir="auto"
          sx={{ overflowWrap: "anywhere" }}
        >
          {status.currentItem}
        </Typography>
      )}
      {total > 0 && (
        <Typography variant="caption" color="text.secondary">
          {bytes}
        </Typography>
      )}
    </Stack>
  );
}
