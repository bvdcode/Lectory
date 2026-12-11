import EditOutlined from "@mui/icons-material/EditOutlined";
import { Box, IconButton, Tooltip, Typography } from "@mui/material";
import { revealEditAction } from "./libraryEditAction";

export default function LibraryTitle({
  title,
  variant,
  edit,
  component = "h1",
  centered = false,
}: {
  title: string;
  variant: "h3" | "h4" | "subtitle1";
  edit?: { label: string; onClick: () => void };
  component?: "h1" | "h2";
  centered?: boolean;
}) {
  return (
    <Box
      sx={{
        containerType: "inline-size",
        flex: centered ? "0 0 auto" : 1,
        minWidth: 0,
        display: centered ? "grid" : undefined,
        gridTemplateColumns: centered ? "minmax(0, 1fr)" : undefined,
        justifyItems: centered ? "center" : undefined,
      }}
    >
      <Typography
        component={component}
        variant={variant}
        aria-label={edit ? title : undefined}
        sx={(theme) => ({
          position: "relative",
          maxWidth: "100%",
          width: "fit-content",
          fontSize: variant === "h3" ? { xs: "1.5rem", sm: "2rem" } : undefined,
          fontWeight: 700,
          overflowWrap: "anywhere",
          lineHeight: centered ? 1.5 : undefined,
          textAlign: centered ? "center" : undefined,
          ...revealEditAction(theme),
        })}
      >
        {centered ? (
          <Box
            component="bdi"
            title={title}
            sx={{
              display: { xs: "-webkit-box", sm: "block" },
              overflow: "hidden",
              textOverflow: "ellipsis",
              whiteSpace: { xs: "normal", sm: "nowrap" },
              WebkitBoxOrient: "vertical",
              WebkitLineClamp: 2,
            }}
          >
            {title}
          </Box>
        ) : (
          <bdi>{title}</bdi>
        )}
        {edit && (
          <Box
            component="span"
            sx={(theme) => ({
              position: "absolute",
              insetInlineStart: centered
                ? `min(100%, calc((100cqi + 100%) / 2 - ${theme.spacing(4)}))`
                : `min(100%, calc(100cqi - ${theme.spacing(4)}))`,
              insetBlockStart: "50%",
              transform: "translateY(-50%)",
              display: "flex",
              justifyContent: "flex-end",
              width: theme.spacing(4),
              zIndex: 1,
            })}
          >
            <Tooltip title={edit.label}>
              <IconButton
                size="small"
                data-edit-action
                aria-label={edit.label}
                onClick={edit.onClick}
                sx={{
                  p: 0.25,
                  bgcolor: "background.default",
                  "&:hover": { bgcolor: "background.paper" },
                }}
              >
                <EditOutlined fontSize="small" />
              </IconButton>
            </Tooltip>
          </Box>
        )}
      </Typography>
    </Box>
  );
}
