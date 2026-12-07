import ContentCopyOutlined from "@mui/icons-material/ContentCopyOutlined";
import { IconButton, InputAdornment, TextField, Tooltip } from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import { useRef } from "react";
import { useTranslation } from "react-i18next";

export default function CourseImportLinkField({ url }: { url: string }) {
  const { t } = useTranslation();
  const input = useRef<HTMLInputElement>(null);
  const copy = useMutation({
    mutationFn: () => navigator.clipboard.writeText(url),
    onError: () => {
      input.current?.focus();
      input.current?.select();
    },
  });
  const label = t(
    copy.isSuccess ? "library.transfer.copied" : "library.transfer.copy",
  );
  return (
    <TextField
      size="small"
      label={t("library.transfer.link")}
      helperText={t("library.transfer.expires")}
      value={url}
      inputRef={input}
      fullWidth
      slotProps={{
        input: {
          readOnly: true,
          endAdornment: (
            <InputAdornment position="end">
              <Tooltip title={label}>
                <IconButton
                  type="button"
                  edge="end"
                  size="small"
                  aria-label={label}
                  onClick={() => copy.mutate()}
                >
                  <ContentCopyOutlined fontSize="small" />
                </IconButton>
              </Tooltip>
            </InputAdornment>
          ),
        },
        htmlInput: { dir: "ltr" },
      }}
    />
  );
}
