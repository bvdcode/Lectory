import AutoStoriesOutlined from "@mui/icons-material/AutoStoriesOutlined";
import VisibilityOffOutlined from "@mui/icons-material/VisibilityOffOutlined";
import { Box } from "@mui/material";
import { concealedImageStyle } from "./courseContentWarning";
import StudyStatus from "./StudyStatus";

export default function LibraryTileCover({
  coverUrl,
  concealCover,
  importing,
  hasActions,
  percent,
}: {
  coverUrl?: string;
  concealCover: boolean;
  importing: boolean;
  hasActions: boolean;
  percent?: number;
}) {
  return (
    <Box
      sx={{
        position: "relative",
        overflow: "hidden",
        aspectRatio: "2.35 / 1",
        minHeight: 96,
        maxHeight: 235,
        display: "grid",
        placeItems: "center",
        filter: importing ? "grayscale(1)" : undefined,
        bgcolor: "brand.main",
        color: "primary.main",
        "&::before, &::after": {
          content: '""',
          position: "absolute",
          width: "62%",
          aspectRatio: "1",
          border: 1,
          borderColor: "brand.ring",
          borderRadius: 4,
          transform: "rotate(-18deg)",
        },
        "&::before": { insetInlineStart: "-14%", top: "26%" },
        "&::after": { insetInlineEnd: "-19%", bottom: "28%" },
      }}
    >
      {percent === 100 && (
        <Box
          sx={{
            position: "absolute",
            insetBlockStart: 10,
            insetInlineStart: hasActions ? 10 : undefined,
            insetInlineEnd: hasActions ? undefined : 10,
            zIndex: 2,
            bgcolor: "background.paper",
            borderRadius: 5,
            px: 1.25,
            py: 0.6,
            boxShadow: 1,
          }}
        >
          <StudyStatus percent={100} />
        </Box>
      )}
      {coverUrl ? (
        <Box
          component="img"
          src={coverUrl}
          alt=""
          loading="lazy"
          sx={{
            position: "absolute",
            inset: 0,
            width: "100%",
            height: "100%",
            objectFit: "cover",
            zIndex: 1,
            ...(concealCover && concealedImageStyle),
          }}
        />
      ) : (
        !concealCover && <AutoStoriesOutlined sx={{ fontSize: 44 }} />
      )}
      {concealCover && (
        <Box
          sx={{
            display: "grid",
            placeItems: "center",
            zIndex: 1,
            bgcolor: "background.paper",
            color: "text.secondary",
            borderRadius: "50%",
            p: 1,
          }}
        >
          <VisibilityOffOutlined />
        </Box>
      )}
    </Box>
  );
}
