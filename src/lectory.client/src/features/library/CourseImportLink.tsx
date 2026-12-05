import ContentCopyOutlined from "@mui/icons-material/ContentCopyOutlined";
import LinkRounded from "@mui/icons-material/LinkRounded";
import {
  Alert,
  Button,
  IconButton,
  InputAdornment,
  Stack,
  TextField,
  Tooltip,
} from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import { useRef } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { createCourseImportLink } from "./courseTransferApi";

export default function CourseImportLink({
  course,
  token,
  disabled,
}: {
  course: string;
  token: string;
  disabled: boolean;
}) {
  const { t } = useTranslation();
  const input = useRef<HTMLInputElement>(null);
  const link = useMutation({
    mutationFn: () => createCourseImportLink(course, token),
  });
  const copy = useMutation({
    mutationFn: (url: string) => navigator.clipboard.writeText(url),
    onError: () => {
      input.current?.focus();
      input.current?.select();
    },
  });

  return (
    <Stack spacing={1}>
      {link.data ? (
        <TextField
          size="small"
          label={t("library.transfer.link")}
          helperText={t("library.transfer.expires")}
          value={link.data.url}
          inputRef={input}
          fullWidth
          slotProps={{
            input: {
              readOnly: true,
              endAdornment: (
                <InputAdornment position="end">
                  <Tooltip
                    title={t(
                      copy.isSuccess
                        ? "library.transfer.copied"
                        : "library.transfer.copy",
                    )}
                  >
                    <IconButton
                      type="button"
                      edge="end"
                      size="small"
                      aria-label={t("library.transfer.copy")}
                      onClick={() => copy.mutate(link.data.url)}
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
      ) : (
        <Button
          type="button"
          size="small"
          startIcon={<LinkRounded />}
          disabled={disabled}
          loading={link.isPending}
          sx={{ alignSelf: "flex-start" }}
          onClick={() => link.mutate()}
        >
          {t("library.transfer.generate")}
        </Button>
      )}
      {link.error && (
        <Alert severity="error">{apiErrorMessage(link.error, t)}</Alert>
      )}
    </Stack>
  );
}
