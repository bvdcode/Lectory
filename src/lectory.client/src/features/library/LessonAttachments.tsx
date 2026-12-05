import AttachFileOutlinedIcon from "@mui/icons-material/AttachFileOutlined";
import DeleteOutlinedIcon from "@mui/icons-material/DeleteOutlined";
import { Alert, Box, Button, IconButton, Stack } from "@mui/material";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  attachmentPreviewUrl,
  attachmentUrl,
  type LessonAttachment,
} from "./attachmentApi";
import LessonAttachmentPreview from "./LessonAttachmentPreview";

const fileButton = {
  minWidth: 0,
  maxWidth: "100%",
  justifyContent: "flex-start",
  textAlign: "start",
  px: 0.75,
  borderColor: "divider",
  "& .MuiButton-startIcon": { flexShrink: 0, marginInlineEnd: 0.5 },
} as const;

type Props = {
  user: string;
  lesson: string;
  files?: LessonAttachment[];
  error?: Error | null;
  retry: () => void;
  addAction?: React.ReactNode;
  onRemove?: (file: LessonAttachment) => void;
};

export default function LessonAttachments({
  user,
  lesson,
  files,
  error,
  retry,
  addAction,
  onRemove,
}: Props) {
  const { t } = useTranslation();
  const [preview, setPreview] = useState<LessonAttachment>();
  if (!files?.length && !error && !addAction) {
    return null;
  }

  return (
    <Stack
      component="section"
      spacing={0.5}
      aria-label={t("library.attachments")}
    >
      {addAction && <Box sx={{ alignSelf: "flex-start" }}>{addAction}</Box>}
      {error && (
        <Alert
          severity="error"
          action={
            <Button size="small" onClick={retry}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(error, t)}
        </Alert>
      )}
      {!!files?.length && (
        <Stack
          component="ul"
          direction="row"
          useFlexGap
          spacing={0.75}
          sx={{ m: 0, p: 0, flexWrap: "wrap", listStyle: "none" }}
        >
          {files.map((file) => {
            const name = file.name.toLowerCase();
            const markdown = name.endsWith(".md") || name.endsWith(".markdown");
            const label = (
              <Box
                component="bdi"
                sx={{ minWidth: 0, overflowWrap: "anywhere" }}
              >
                {file.name}
              </Box>
            );
            const button = {
              size: "small",
              variant: "outlined",
              color: "inherit",
              startIcon: <AttachFileOutlinedIcon fontSize="small" />,
              sx: fileButton,
            } as const;

            return (
              <Stack
                component="li"
                direction="row"
                spacing={0.25}
                key={file.id}
                sx={{ minWidth: 0, maxWidth: "100%", alignItems: "center" }}
              >
                {markdown ? (
                  <Button
                    {...button}
                    type="button"
                    onClick={() => setPreview(file)}
                  >
                    {label}
                  </Button>
                ) : (
                  <Button
                    {...button}
                    component="a"
                    href={
                      file.canPreview
                        ? attachmentPreviewUrl(lesson, file.id)
                        : attachmentUrl(lesson, file.id)
                    }
                    download={file.canPreview ? undefined : file.name}
                    target={file.canPreview ? "_blank" : undefined}
                    rel={file.canPreview ? "noopener" : undefined}
                  >
                    {label}
                  </Button>
                )}
                {onRemove && (
                  <IconButton
                    size="small"
                    aria-label={t("library.deleteAttachment") + " " + file.name}
                    onClick={() => onRemove(file)}
                    sx={{ flexShrink: 0 }}
                  >
                    <DeleteOutlinedIcon fontSize="small" />
                  </IconButton>
                )}
              </Stack>
            );
          })}
        </Stack>
      )}
      {preview && (
        <LessonAttachmentPreview
          user={user}
          lesson={lesson}
          file={preview}
          close={() => setPreview(undefined)}
        />
      )}
    </Stack>
  );
}
