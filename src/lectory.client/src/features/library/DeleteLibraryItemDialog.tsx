import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Typography,
} from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useId } from "react";
import { useTranslation } from "react-i18next";
import { ApiError } from "../../shared/apiRequest";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { attachmentKey, deleteAttachment } from "./attachmentApi";
import { deleteItem, libraryQueryKey } from "./libraryApi";

type Collection =
  | { collection: "categories" | "lessons" }
  | { collection: "attachments"; lessonId: string };

function titleKey(collection: Collection["collection"]) {
  switch (collection) {
    case "categories":
      return "library.deleteCourse";
    case "lessons":
      return "library.deleteLesson";
    case "attachments":
      return "library.deleteAttachment";
  }
}

export default function DeleteLibraryItemDialog({
  item,
  userId,
  requestToken,
  onClose,
  onDeleted,
  ...target
}: {
  item: { id: string; title: string };
  userId: string;
  requestToken: string;
  onClose: () => void;
  onDeleted: () => void;
} & Collection) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const titleId = useId();
  const deletion = useMutation({
    mutationFn: () =>
      target.collection === "attachments"
        ? deleteAttachment(target.lessonId, item.id, requestToken)
        : deleteItem(target.collection, item.id, requestToken),
    onSuccess: () => {
      onDeleted();
      const queryKey =
        target.collection === "attachments"
          ? attachmentKey(userId, target.lessonId)
          : libraryQueryKey(userId);
      void queryClient.invalidateQueries({ queryKey });
    },
  });
  const conflict =
    target.collection === "categories" &&
    deletion.error instanceof ApiError &&
    deletion.error.status === 409;
  return (
    <Dialog
      open
      onClose={deletion.isPending ? undefined : onClose}
      aria-labelledby={titleId}
    >
      <DialogTitle id={titleId}>{t(titleKey(target.collection))}</DialogTitle>
      <DialogContent dividers>
        <Typography sx={{ overflowWrap: "anywhere" }}>{item.title}</Typography>
        {deletion.isError && (
          <Alert severity="error" sx={{ mt: 1.5 }}>
            {conflict
              ? t("library.courseNotEmpty")
              : apiErrorMessage(deletion.error, t)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button autoFocus onClick={onClose} disabled={deletion.isPending}>
          {t("common.cancel")}
        </Button>
        <Button
          color="error"
          onClick={() => deletion.mutate()}
          loading={deletion.isPending}
        >
          {t("library.delete")}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
