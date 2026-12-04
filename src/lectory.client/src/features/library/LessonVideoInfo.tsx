import InfoOutlined from "@mui/icons-material/InfoOutlined";
import {
  Alert,
  Box,
  CircularProgress,
  Popover,
  Stack,
  Typography,
} from "@mui/material";
import { useTheme } from "@mui/material/styles";
import { useQuery } from "@tanstack/react-query";
import { MediaChromeButton } from "media-chrome/react";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { formatVideoTime } from "./formatVideoTime";
import { libraryQueryKey, readVideoInfo, type Lesson } from "./libraryApi";

function formatBytes(bytes: number, language: string) {
  if (bytes >= 1_000_000) {
    return new Intl.NumberFormat(language, {
      style: "unit",
      unit: "megabyte",
      maximumFractionDigits: 1,
    }).format(bytes / 1_000_000);
  }
  return new Intl.NumberFormat(language, {
    style: "unit",
    unit: "kilobyte",
    maximumFractionDigits: 1,
  }).format(bytes / 1_000);
}

function formatCodec(codec: string) {
  return codec === "h264" ? "H.264" : codec.toUpperCase();
}

export default function LessonVideoInfo({
  lesson,
  user,
}: {
  lesson: Lesson;
  user: string;
}) {
  const { t, i18n } = useTranslation();
  const theme = useTheme();
  const popoverId = useId();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const query = useQuery({
    queryKey: libraryQueryKey(
      user,
      "video-info",
      lesson.id,
      lesson.updatedAtVersion ?? "",
    ),
    queryFn: ({ signal }) => readVideoInfo(lesson.id, signal),
    staleTime: 300000,
    retry: false,
  });
  const label = t("study.videoDetails.title");
  const info = query.data;
  const horizontal = theme.direction === "rtl" ? "left" : "right";
  const decimal = new Intl.NumberFormat(i18n.language, {
    maximumFractionDigits: 2,
  });

  const rows = info
    ? [
        [
          t("study.videoDetails.size"),
          formatBytes(info.sizeBytes, i18n.language),
        ],
        [t("study.videoDetails.container"), info.container.toUpperCase()],
        [t("study.videoDetails.videoCodec"), formatCodec(info.videoCodec)],
        [
          t("study.videoDetails.audioCodec"),
          info.audioCodecs.map(formatCodec).join(", "),
        ],
        [
          t("study.videoDetails.resolution"),
          info.width && info.height ? `${info.width} × ${info.height}` : null,
        ],
        [
          t("study.videoDetails.duration"),
          info.durationSeconds === null
            ? null
            : formatVideoTime(info.durationSeconds * 1000),
        ],
        [
          t("study.videoDetails.frameRate"),
          info.frameRate === null ? null : decimal.format(info.frameRate),
        ],
        [
          t("study.videoDetails.averageBitrate"),
          info.durationSeconds
            ? decimal.format(
                (info.sizeBytes * 8) / info.durationSeconds / 1_000_000,
              )
            : null,
        ],
      ]
    : [];

  return (
    <>
      <MediaChromeButton
        tooltipPlacement="bottom"
        aria-label={label}
        aria-haspopup="dialog"
        aria-expanded={Boolean(anchor)}
        aria-controls={anchor ? popoverId : undefined}
        onClick={(event) => setAnchor(event.currentTarget)}
        onKeyDown={(event) => {
          if (event.key === " " || event.key === "Enter") {
            event.preventDefault();
            event.stopPropagation();
            setAnchor(event.currentTarget);
          }
        }}
      >
        <InfoOutlined fontSize="small" />
        <span slot="tooltip-content" dir="auto">
          {label}
        </span>
      </MediaChromeButton>
      <Popover
        open={Boolean(anchor)}
        anchorEl={anchor}
        onClose={() => setAnchor(null)}
        container={
          document.fullscreenElement instanceof HTMLElement
            ? document.fullscreenElement
            : undefined
        }
        anchorOrigin={{ vertical: "bottom", horizontal }}
        transformOrigin={{ vertical: "top", horizontal }}
        slotProps={{
          paper: {
            id: popoverId,
            role: "dialog",
            "aria-label": label,
            sx: { p: 2, width: 320, lineHeight: "normal" },
          },
        }}
      >
        <Stack spacing={1.5}>
          {query.isPending && (
            <CircularProgress size={24} aria-label={t("common.loading")} />
          )}
          {query.error && (
            <Alert severity="error">{apiErrorMessage(query.error, t)}</Alert>
          )}
          {info && (
            <>
              <Box component="dl" sx={{ m: 0 }}>
                {rows.map(([name, value]) =>
                  value ? (
                    <Stack
                      key={name}
                      direction="row"
                      spacing={1.5}
                      sx={{ justifyContent: "space-between", py: 0.5 }}
                    >
                      <Typography
                        component="dt"
                        variant="body2"
                        color="text.secondary"
                      >
                        {name}
                      </Typography>
                      <Typography
                        component="dd"
                        variant="body2"
                        sx={{
                          m: 0,
                          minWidth: 0,
                          textAlign: "end",
                          overflowWrap: "anywhere",
                        }}
                      >
                        <bdi>{value}</bdi>
                      </Typography>
                    </Stack>
                  ) : null,
                )}
              </Box>
              {!info.matchesRecommendedFormat && (
                <Alert severity="warning">
                  {t("study.videoDetails.compatibility")}
                </Alert>
              )}
            </>
          )}
        </Stack>
      </Popover>
    </>
  );
}
