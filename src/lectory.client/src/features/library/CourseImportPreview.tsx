import { Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import type { CourseTransferPreview } from "./courseTransferApi";
import { formatBytes } from "./formatBytes";
import { LibraryDescriptionExcerpt } from "./LibraryDescription";

export default function CourseImportPreview({
  preview,
}: {
  preview: CourseTransferPreview;
}) {
  const { t, i18n } = useTranslation();
  return (
    <Stack spacing={1}>
      <Typography
        component="h2"
        variant="h6"
        dir="auto"
        sx={{ overflowWrap: "anywhere" }}
      >
        {preview.title}
      </Typography>
      {preview.author && (
        <Typography
          variant="body2"
          color="text.secondary"
          dir="auto"
          sx={{ overflowWrap: "anywhere" }}
        >
          {preview.author}
        </Typography>
      )}
      <Typography variant="body2" color="text.secondary">
        {t("library.lessonCount", {
          count: preview.lessonCount,
        })}{" "}
        · {formatBytes(preview.totalBytes, i18n.language)}
      </Typography>
      {preview.description && (
        <Typography
          variant="body2"
          color="text.secondary"
          dir="auto"
          sx={{ overflowWrap: "anywhere" }}
        >
          <LibraryDescriptionExcerpt text={preview.description} />
        </Typography>
      )}
    </Stack>
  );
}
