import { alpha, Box } from "@mui/material";
import {
  MediaControlBar,
  MediaController,
  MediaFullscreenButton,
  MediaMuteButton,
  MediaPipButton,
  MediaPlaybackRateButton,
  MediaPlayButton,
  MediaTimeDisplay,
  MediaTimeRange,
  MediaVolumeRange,
} from "media-chrome/react";
import type { ReactNode } from "react";
import { useTranslation } from "react-i18next";

export default function LessonVideoChrome({
  children,
  info,
}: {
  children: ReactNode;
  info: ReactNode;
}) {
  const { i18n } = useTranslation();
  return (
    <Box
      component={MediaController}
      lang={i18n.resolvedLanguage}
      noVolumePref
      noMutedPref
      noSubtitlesLangPref
      sx={(theme) => ({
        display: "block",
        width: "100%",
        aspectRatio: "16 / 9",
        bgcolor: "brand.video",
        borderRadius: 2,
        "--media-primary-color": theme.palette.common.white,
        "--media-control-background": "transparent",
        "--media-control-hover-background": alpha(
          theme.palette.common.white,
          0.2,
        ),
        "--media-tooltip-background-color": theme.palette.brand.video,
        "--media-tooltip-distance": theme.spacing(0.5),
        "--media-tooltip-border-radius": theme.spacing(0.75),
        "--media-font-family": theme.typography.fontFamily,
        "--media-font-size": "0.75rem",
        "--media-font-weight": theme.typography.fontWeightMedium,
        "--media-button-padding": theme.spacing(1),
        "--media-control-height": "20px",
        "--media-focus-box-shadow": `inset 0 0 0 2px ${theme.palette.common.white}`,
        "&:fullscreen": { borderRadius: 0 },
        "& [aria-expanded=true], &:has(media-time-range:hover) media-control-bar > [role=button]":
          {
            "--media-tooltip-display": "none",
          },
        "@media (hover: none)": {
          "& media-control-bar > :not(:focus-visible)": {
            "--media-tooltip-display": "none",
          },
        },
        "@media (prefers-reduced-motion: reduce)": {
          "--media-control-transition-in": "none",
          "--media-control-transition-out": "none",
          "& ::part(tooltip)": { transition: "none" },
          "& media-time-range::part(preview-box)": { transition: "none" },
        },
        "& > video": { display: "block", objectFit: "contain" },
        "& media-control-bar": { alignItems: "center" },
        "& media-control-bar > :where([role=button])": {
          boxSizing: "border-box",
          minWidth: 40,
          minHeight: 40,
          borderRadius: 1,
          flexShrink: 0,
        },
        "& [data-video-top]": {
          alignSelf: "end",
          p: 0.5,
          "& > media-chrome-button": {
            filter: `drop-shadow(0 1px 3px ${theme.palette.brand.video})`,
          },
        },
        "& [data-video-bottom]": {
          px: 1,
          pt: 1.5,
          pb: 0.5,
          background: `linear-gradient(transparent, ${alpha(theme.palette.brand.video, 0.9)} 55%)`,
        },
        "& media-time-display": {
          px: 0.5,
          marginInlineEnd: "auto",
          fontVariantNumeric: "tabular-nums",
          whiteSpace: "nowrap",
        },
        "& :is(media-time-range, media-volume-range)": {
          "--media-control-hover-background": "transparent",
        },
        "& media-time-range": {
          "--media-range-track-height": "3px",
          "--media-range-thumb-width": "10px",
          "--media-range-thumb-height": "10px",
          "--media-range-thumb-border-radius": "50%",
          "--media-preview-time-background":
            "var(--media-tooltip-background-color)",
          "--media-preview-time-border-radius":
            "var(--media-tooltip-border-radius)",
          "--media-preview-time-text-shadow": "none",
          "--media-preview-box-margin": `0 0 ${theme.spacing(5.5)}`,
          "--media-preview-time-padding": theme.spacing(0.5, 1),
          "--media-box-arrow-background":
            "var(--media-tooltip-background-color)",
          "--media-preview-transition-delay-in": "100ms",
          "--media-preview-transition-duration-in": "150ms",
          "--media-range-padding": theme.spacing(0.5),
        },
        "& media-volume-range": {
          width: 64,
          "--media-range-padding": theme.spacing(0.5),
        },
        "@container lesson-player (max-width: 420px)": {
          "& media-volume-range": { display: "none" },
        },
        "@container lesson-player (max-width: 320px)": {
          "& media-pip-button": { display: "none" },
        },
      })}
    >
      {children}
      <MediaControlBar slot="top-chrome" data-video-top>
        {info}
      </MediaControlBar>
      <Box data-video-bottom sx={{ alignSelf: "stretch" }} dir="ltr">
        <Box component={MediaControlBar} sx={{ display: "flex" }}>
          <MediaPlayButton />
          <MediaTimeDisplay showDuration noToggle />
          <MediaMuteButton />
          <MediaVolumeRange />
          <MediaPlaybackRateButton rates={[0.5, 0.75, 1, 1.25, 1.5, 1.75, 2]} />
          <MediaPipButton />
          <MediaFullscreenButton />
        </Box>
        <Box
          component={MediaTimeRange}
          sx={{ display: "flex", width: "100%" }}
        />
      </Box>
    </Box>
  );
}
