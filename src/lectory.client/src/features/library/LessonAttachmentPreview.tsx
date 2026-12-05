import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  LinearProgress,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useId } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  attachmentKey,
  readAttachmentText,
  type LessonAttachment,
} from "./attachmentApi";
import LibraryDescription from "./LibraryDescription";

export default function LessonAttachmentPreview({
  user,
  lesson,
  file,
  close,
}: {
  user: string;
  lesson: string;
  file: LessonAttachment;
  close: () => void;
}) {
  const { t } = useTranslation();
  const titleId = useId();
  const preview = useQuery({
    queryKey: [...attachmentKey(user, lesson), file.id, "text"],
    queryFn: ({ signal }) => readAttachmentText(lesson, file.id, signal),
    gcTime: 0,
  });

  return (
    <Dialog
      open
      onClose={close}
      fullWidth
      maxWidth="md"
      aria-labelledby={titleId}
    >
      <DialogTitle id={titleId} sx={{ overflowWrap: "anywhere" }}>
        <bdi>{file.name}</bdi>
      </DialogTitle>
      <DialogContent dividers>
        {preview.isPending && (
          <LinearProgress aria-label={t("common.loading")} />
        )}
        {preview.isError && (
          <Alert
            severity="error"
            action={
              <Button color="inherit" onClick={() => void preview.refetch()}>
                {t("common.retry")}
              </Button>
            }
          >
            {apiErrorMessage(preview.error, t)}
          </Alert>
        )}
        {preview.isSuccess && <LibraryDescription text={preview.data} />}
      </DialogContent>
      <DialogActions>
        <Button onClick={close}>{t("common.close")}</Button>
      </DialogActions>
    </Dialog>
  );
}
