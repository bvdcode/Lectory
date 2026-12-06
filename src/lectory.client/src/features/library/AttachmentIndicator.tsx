import AttachFileOutlined from "@mui/icons-material/AttachFileOutlined";
import { Box, Tooltip } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function AttachmentIndicator({ count }: { count: number }) {
  const { t } = useTranslation();
  const label = t("library.attachmentTotal", { count });
  return (
    <Tooltip title={label}>
      <Box
        component="span"
        role="img"
        aria-label={label}
        sx={(theme) => ({
          position: "absolute",
          insetBlockStart: theme.spacing(0.5),
          insetInlineEnd: theme.spacing(0.5),
          display: "inline-flex",
          p: 0.25,
          borderRadius: 1,
          bgcolor: "background.paper",
          color: "text.primary",
          fontSize: "0.875rem",
        })}
      >
        <AttachFileOutlined fontSize="inherit" />
      </Box>
    </Tooltip>
  );
}
