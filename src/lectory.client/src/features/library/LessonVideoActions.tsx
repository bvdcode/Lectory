import DeleteOutlineRounded from "@mui/icons-material/DeleteOutlineRounded";
import FileUploadOutlined from "@mui/icons-material/FileUploadOutlined";
import { Box, Button, Stack } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function LessonVideoActions({
  videoAction,
  compact,
  busy,
  onChoose,
  onDelete,
}: {
  videoAction: string;
  compact: boolean;
  busy: boolean;
  onChoose: () => void;
  onDelete?: () => void;
}) {
  const { t } = useTranslation();
  return (
    <Stack
      direction="row"
      useFlexGap
      spacing={0.5}
      sx={{ minWidth: 0, alignItems: "center" }}
    >
      <Button
        variant="outlined"
        size={compact ? "small" : "medium"}
        aria-label={videoAction}
        disabled={busy}
        onClick={onChoose}
        sx={{ minWidth: { xs: 36, sm: 64 }, gap: 0.75 }}
      >
        <FileUploadOutlined fontSize="small" />
        <Box
          component="span"
          sx={{
            display: compact ? { xs: "none", sm: "inline" } : undefined,
          }}
        >
          {videoAction}
        </Box>
      </Button>
      {onDelete && (
        <Button
          size="small"
          color="error"
          aria-label={t("library.delete")}
          disabled={busy}
          onClick={onDelete}
          sx={{ minWidth: { xs: 36, sm: 64 }, gap: 0.75 }}
        >
          <DeleteOutlineRounded fontSize="small" />
          <Box component="span" sx={{ display: { xs: "none", sm: "inline" } }}>
            {t("library.delete")}
          </Box>
        </Button>
      )}
    </Stack>
  );
}
