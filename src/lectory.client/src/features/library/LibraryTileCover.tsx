import AutoStoriesOutlined from "@mui/icons-material/AutoStoriesOutlined";
import VisibilityOffOutlined from "@mui/icons-material/VisibilityOffOutlined";
import { Box, SvgIcon } from "@mui/material";
import { useTranslation } from "react-i18next";
import { concealedImageStyle } from "./courseContentWarning";
import StudyStatus from "./StudyStatus";

export default function LibraryTileCover({
  coverUrl,
  concealCover,
  importing,
  hasActions,
  percent,
  completionMedal,
}: {
  coverUrl?: string;
  concealCover: boolean;
  importing: boolean;
  hasActions: boolean;
  percent?: number;
  completionMedal: boolean;
}) {
  const { t, i18n } = useTranslation();
  const showMedal = percent === 100 && completionMedal;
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
      {showMedal && (
        <Box
          role="img"
          aria-label={t("study.completed", {
            percent: new Intl.NumberFormat(i18n.language, {
              style: "percent",
            }).format(1),
          })}
          sx={{
            position: "absolute",
            inset: 0,
            zIndex: 2,
            display: "grid",
            placeItems: "center",
            pointerEvents: "none",
          }}
        >
          <SvgIcon
            viewBox="0 0 100 100"
            sx={(theme) => ({
              width: "auto",
              height: "94%",
              color: "success.main",
              filter: `drop-shadow(0 1px 1.5px ${theme.alpha(theme.palette.brand.video, 0.76)})`,
            })}
          >
            <g
              fill="none"
              stroke="currentColor"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <path
                d="M26 60 16 90l15-4 9 9 7-25m27-10 10 30-15-4-9 9-7-25"
                strokeWidth="3.5"
              />
              <circle cx="50" cy="39" r="31" strokeWidth="4.5" />
              <circle
                cx="50"
                cy="39"
                r="24.5"
                strokeWidth="1.5"
                opacity=".75"
              />
              <path d="m35 39 10 10 20-20" strokeWidth="6" />
            </g>
          </SvgIcon>
        </Box>
      )}
      {percent === 100 && !showMedal && (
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
        !concealCover &&
        !showMedal && <AutoStoriesOutlined sx={{ fontSize: 44 }} />
      )}
      {concealCover && (
        <Box
          sx={{
            display: "grid",
            placeItems: "center",
            zIndex: showMedal ? 2 : 1,
            position: showMedal ? "absolute" : undefined,
            insetBlockEnd: showMedal ? 8 : undefined,
            insetInlineStart: showMedal ? 8 : undefined,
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
