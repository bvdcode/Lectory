import { Box, LinearProgress, Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function VideoUploadProgress({ percent }: { percent: number }) {
  const { t, i18n } = useTranslation();
  return (
    <Stack direction="row" spacing={2} sx={{ alignItems: "center" }}>
      <Box sx={{ flex: 1 }}>
        <LinearProgress
          variant="determinate"
          aria-label={t("library.uploadLessonMedia")}
          value={percent * 100}
        />
      </Box>
      <Typography variant="body2">
        {new Intl.NumberFormat(i18n.language, { style: "percent" }).format(
          percent,
        )}
      </Typography>
    </Stack>
  );
}
