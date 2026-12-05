import { alpha, Box } from "@mui/material";
import {
  MediaCaptionsButton,
  MediaControlBar,
  MediaController,
  MediaFullscreenButton,
  MediaMuteButton,
  MediaPipButton,
  MediaPlaybackRateButton,
  MediaPreviewThumbnail,
  MediaPreviewTimeDisplay,
  MediaPlayButton,
  MediaTimeDisplay,
  MediaTimeRange,
  MediaVolumeRange,
} from "media-chrome/react";
import {
  MediaCaptionsMenu,
  MediaCaptionsMenuButton,
} from "media-chrome/react/menu";
import type { ReactNode } from "react";
import { useTranslation } from "react-i18next";

export default function LessonVideoChrome({
  children,
  info,
  subtitleLabels,
}: {
  children: ReactNode;
  info: ReactNode;
  subtitleLabels: string[];
}) {
  const { i18n } = useTranslation();
  const hasSubtitles = subtitleLabels.length > 0;
  const singleSubtitle =
    subtitleLabels.length === 1 ? subtitleLabels[0] : undefined;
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
        borderRadius: "var(--lesson-video-radius)",
        overflow: "visible",
        "--lesson-video-radius": theme.spacing(1.5),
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
        "&:fullscreen": {
          "--lesson-video-radius": "0px",
          "& [data-video-bottom]": { pb: 3.5 },
        },
        "& [aria-expanded=true], &:has(media-time-range:hover) media-control-bar > :is([role=button], [role=switch])":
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
        "& > video": {
          display: "block",
          objectFit: "contain",
          outline: "none",
          borderRadius: "var(--lesson-video-radius)",
        },
        "&:has(> video:focus-visible) media-time-range": {
          "--media-range-thumb-box-shadow": `0 0 0 2px ${theme.palette.primary.main}`,
        },
        "& media-control-bar": { alignItems: "center" },
        "& media-control-bar > :where([role=button], [role=switch])": {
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
          pb: 1.5,
          "--media-control-shadow": `0 1px 3px ${theme.palette.brand.video}`,
          "& media-control-bar": {
            textShadow: "var(--media-control-shadow)",
            "& > :is([role=button], [role=switch])": {
              filter: "drop-shadow(var(--media-control-shadow))",
            },
          },
        },
        "& media-captions-menu": {
          "--media-menu-background": theme.palette.brand.video,
          "--media-menu-border-radius": theme.spacing(1),
          "--media-menu-border": `1px solid ${alpha(theme.palette.common.white, 0.2)}`,
          boxShadow: theme.shadows[4],
          maxWidth: "min(18rem, 80cqw)",
          "--media-menu-item-max-width": "min(14rem, 64cqw)",
          "&::part(menu-item)": { py: 0.25 },
        },
        "& media-time-display": {
          px: 0.75,
          py: 0,
          bgcolor: alpha(theme.palette.brand.video, 0.78),
          borderRadius: 0.5,
          marginInlineEnd: "auto",
          fontVariantNumeric: "tabular-nums",
          whiteSpace: "nowrap",
        },
        "& :is(media-time-range, media-volume-range)": {
          "--media-control-hover-background": "transparent",
          "--media-range-track-box-shadow": `0 0 0 1px ${alpha(theme.palette.brand.video, 0.7)}`,
          "--media-range-thumb-box-shadow": "var(--media-control-shadow)",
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
          "--media-preview-box-margin": 0,
          "--media-preview-time-padding": theme.spacing(0.5, 1),

          "--media-preview-transition-delay-in": "100ms",
          "--media-preview-transition-duration-in": "150ms",
          "--media-range-padding": theme.spacing(0.5),
        },
        "& media-time-range::part(preview-box)": {
          top: `calc(var(--media-control-height) / 2 + var(--media-range-padding) + ${theme.spacing(1)})`,
          bottom: "auto",
          width: 160,
        },
        "& media-time-range[mediapreviewimage] media-preview-time-display": {
          minWidth: 0,
        },
        "& media-preview-thumbnail": {
          position: "absolute",
          bottom: `calc(100% + ${theme.spacing(4)})`,
          maxWidth: 160,
          maxHeight: 90,
          bgcolor: "brand.video",
          borderRadius: 0.75,
          boxShadow: theme.shadows[4],
          outline: `1px solid ${alpha(theme.palette.common.white, 0.24)}`,
          pointerEvents: "none",
        },
        "& media-volume-range": {
          width: 64,
          "--media-range-padding": theme.spacing(0.5),
        },
        "@container lesson-player (max-width: 420px)": {
          "& media-volume-range": { display: "none" },
        },
        "@container lesson-player (max-width: 370px)": {
          "& [data-has-subtitles] > media-pip-button": { display: "none" },
          "& [data-has-subtitles] > :is([role=button], [role=switch])": {
            minWidth: 36,
            "--media-button-padding": theme.spacing(0.75),
          },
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
        <Box
          component={MediaControlBar}
          data-has-subtitles={hasSubtitles ? "" : undefined}
          sx={{ display: "flex" }}
        >
          <MediaPlayButton />
          <MediaTimeDisplay showDuration noToggle />
          <MediaMuteButton />
          <MediaVolumeRange />
          <MediaPlaybackRateButton rates={[0.5, 0.75, 1, 1.25, 1.5, 1.75, 2]} />
          {singleSubtitle && (
            <MediaCaptionsButton>
              <span slot="tooltip-enable">{singleSubtitle}</span>
              <span slot="tooltip-disable">{singleSubtitle}</span>
            </MediaCaptionsButton>
          )}
          {subtitleLabels.length > 1 && (
            <>
              <MediaCaptionsMenu anchor="auto" hidden />
              <MediaCaptionsMenuButton />
            </>
          )}
          <MediaPipButton />
          <MediaFullscreenButton />
        </Box>
        <Box component={MediaTimeRange} sx={{ display: "flex", width: "100%" }}>
          <MediaPreviewThumbnail slot="preview" aria-hidden />
          <MediaPreviewTimeDisplay slot="preview" />
          <Box
            component="span"
            slot="preview"
            part="arrow"
            aria-hidden
            sx={{
              position: "absolute",
              bottom: "100%",
              borderWidth: "0 6px 5px",
              borderBottomColor: "var(--media-tooltip-background-color)",
            }}
          />
        </Box>
      </Box>
    </Box>
  );
}
