import SchoolOutlined from "@mui/icons-material/SchoolOutlined";
import { Box, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import StudyStatus from "./StudyStatus";

const metadataItem = {
  display: "inline-flex",
  alignItems: "baseline",
  gap: 0.75,
} as const;

export default function CourseMetadata({
  author,
  percent,
  lessonCount,
  variant = "body2",
}: {
  author?: string | null;
  percent?: number;
  lessonCount?: number;
  variant?: "body2" | "caption";
}) {
  const { t } = useTranslation();
  if (!author && percent === undefined && lessonCount === undefined) {
    return null;
  }

  return (
    <Typography
      component="div"
      variant={variant}
      sx={{
        display: "flex",
        alignItems: "center",
        flexWrap: "wrap",
        columnGap: 0.75,
        minWidth: 0,
        overflowWrap: "anywhere",
        color: "text.secondary",
        fontWeight: 500,
      }}
    >
      {author && (
        <Box
          component="span"
          sx={{
            display: "inline-flex",
            alignItems: "center",
            gap: 0.5,
            minWidth: 0,
          }}
        >
          <SchoolOutlined sx={{ fontSize: "1.15em", flexShrink: 0 }} />
          <bdi>{author}</bdi>
        </Box>
      )}
      {percent !== undefined && (
        <Box component="span" sx={metadataItem}>
          {author && <span aria-hidden="true">·</span>}
          {percent === 0 ? (
            <span>{t("study.notStarted")}</span>
          ) : (
            <StudyStatus percent={percent} textVariant="inherit" />
          )}
        </Box>
      )}
      {lessonCount !== undefined && (
        <Box component="span" sx={metadataItem}>
          {(author || percent !== undefined) && (
            <span aria-hidden="true">·</span>
          )}
          <span>{t("library.lessonTotal", { count: lessonCount })}</span>
        </Box>
      )}
    </Typography>
  );
}
