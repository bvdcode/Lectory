import CheckCircleRounded from "@mui/icons-material/CheckCircleRounded";
import { LinearProgress, Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function StudyStatus({
  percent,
  compact = false,
}: {
  percent: number;
  compact?: boolean;
}) {
  const { t, i18n } = useTranslation();
  const value = new Intl.NumberFormat(i18n.language, {
    style: "percent",
  }).format(percent / 100);
  return (
    <Stack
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
      {!compact && percent > 0 && percent < 100 && (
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
        variant="caption"
        noWrap={compact}
        sx={{ fontWeight: percent === 100 ? 700 : 500 }}
      >
        {percent === 100
          ? compact
            ? value
            : t("study.completed", { percent: value })
          : percent > 0
            ? value
            : t("study.notStarted")}
      </Typography>
    </Stack>
  );
}
