import { Box, Typography } from "@mui/material";
import StudyStatus from "./StudyStatus";

export default function CourseMetadata({
  author,
  percent,
  variant = "body2",
}: {
  author?: string | null;
  percent?: number;
  variant?: "body2" | "caption";
}) {
  if (!author && percent === undefined) {
    return null;
  }

  return (
    <Typography
      component="div"
      variant={variant}
      sx={{
        display: "flex",
        alignItems: "baseline",
        flexWrap: "wrap",
        columnGap: 0.75,
        minWidth: 0,
        overflowWrap: "anywhere",
        color: "text.secondary",
        fontWeight: 500,
      }}
    >
      {author && <bdi>{author}</bdi>}
      {percent !== undefined && (
        <Box
          component="span"
          sx={{
            display: "inline-flex",
            alignItems: "baseline",
            gap: 0.75,
          }}
        >
          {author && <span aria-hidden="true">·</span>}
          <StudyStatus percent={percent} textVariant="inherit" />
        </Box>
      )}
    </Typography>
  );
}
