import CheckCircleRounded from "@mui/icons-material/CheckCircleRounded";
import { LinearProgress, Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function StudyStatus({
  percent,
  compact = false,
  textVariant = "caption",
  showWatched = false,
  showBar = false,
}: {
  percent: number;
  compact?: boolean;
  textVariant?: "caption" | "inherit";
  showWatched?: boolean;
  showBar?: boolean;
}) {
  const { t, i18n } = useTranslation();
  const value = new Intl.NumberFormat(i18n.language, {
    style: "percent",
  }).format(percent / 100);
  return (
    <Stack
      component="span"
      direction="row"
      spacing={0.7}
      sx={{
        alignItems: "center",
        color: percent === 100 ? "success.main" : "text.secondary",
        minWidth: 0,
        flexShrink: compact ? 0 : undefined,
      }}
    >
      {percent === 100 && <CheckCircleRounded sx={{ fontSize: "1rem" }} />}
      {(showBar || (!compact && percent > 0)) && percent < 100 && (
        <LinearProgress
          aria-label={t("study.progress")}
          variant="determinate"
          value={percent}
          sx={{ width: { xs: 30, sm: 52 }, borderRadius: 1, flexShrink: 0 }}
        />
      )}
      <Typography
        component="span"
        title={
          compact && percent === 100
            ? t("study.completed", { percent: value })
            : undefined
        }
        variant={textVariant}
        noWrap={compact}
        sx={{
          fontWeight: textVariant === "caption" && percent === 100 ? 700 : 500,
        }}
      >
        {percent === 100
          ? compact
            ? value
            : t("study.completed", { percent: value })
          : percent > 0 || showBar
            ? showWatched
              ? t("study.watched", { percent: value })
              : value
            : t("study.notStarted")}
      </Typography>
    </Stack>
  );
}
