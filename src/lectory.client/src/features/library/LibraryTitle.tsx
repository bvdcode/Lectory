import EditOutlined from "@mui/icons-material/EditOutlined";
import { Box, IconButton, Tooltip, Typography } from "@mui/material";
import { revealEditAction } from "./libraryEditAction";

export default function LibraryTitle({
  title,
  variant,
  edit,
}: {
  title: string;
  variant: "h3" | "h4";
  edit?: { label: string; onClick: () => void };
}) {
  return (
    <Box sx={{ containerType: "inline-size", flex: 1, minWidth: 0 }}>
      <Typography
        component="h1"
        variant={variant}
        aria-label={edit ? title : undefined}
        sx={(theme) => ({
          position: "relative",
          maxWidth: "100%",
          width: "fit-content",
          fontSize: variant === "h3" ? { xs: "1.5rem", sm: "2rem" } : undefined,
          fontWeight: 700,
          overflowWrap: "anywhere",
          ...revealEditAction(theme),
        })}
      >
        <bdi>{title}</bdi>
        {edit && (
          <Tooltip title={edit.label}>
            <IconButton
              size="small"
              data-edit-action
              aria-label={edit.label}
              onClick={edit.onClick}
              sx={(theme) => ({
                position: "absolute",
                insetInlineStart: `min(100%, calc(100cqi - ${theme.spacing(3)}))`,
                insetBlockStart: 0,
                p: 0.25,
                zIndex: 1,
                bgcolor: "background.default",
                "&:hover": { bgcolor: "background.paper" },
              })}
            >
              <EditOutlined fontSize="small" />
            </IconButton>
          </Tooltip>
        )}
      </Typography>
    </Box>
  );
}
