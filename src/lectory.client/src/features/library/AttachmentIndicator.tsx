import AttachFileOutlined from "@mui/icons-material/AttachFileOutlined";
import { Box, Tooltip } from "@mui/material";

export default function AttachmentIndicator({ label }: { label: string }) {
  return (
    <Tooltip title={label}>
      <Box
        component="span"
        role="img"
        aria-label={label}
        sx={{ display: "inline-flex", flexShrink: 0, fontSize: "1rem" }}
      >
        <AttachFileOutlined fontSize="inherit" />
      </Box>
    </Tooltip>
  );
}
