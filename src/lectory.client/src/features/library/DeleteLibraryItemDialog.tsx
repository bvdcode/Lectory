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
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { deleteAttachment, refreshAttachmentViews } from "./attachmentApi";
import { deleteItem, libraryQueryKey } from "./libraryApi";

type Collection =
  | { collection: "categories"; addedAt: string; lessonCount: number }
  | { collection: "lessons" }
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
      if (target.collection === "attachments") {
        void refreshAttachmentViews(queryClient, userId, target.lessonId);
      } else {
        void queryClient.invalidateQueries({
          queryKey: libraryQueryKey(userId),
        });
      }
    },
  });
  return (
    <Dialog
      open
      onClose={deletion.isPending ? undefined : onClose}
      aria-labelledby={titleId}
    >
      <DialogTitle id={titleId}>{t(titleKey(target.collection))}</DialogTitle>
      <DialogContent dividers>
        <Typography sx={{ overflowWrap: "anywhere" }}>{item.title}</Typography>
        {target.collection === "categories" && (
          <>
            <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
              {target.addedAt} ·{" "}
              {t("library.lessonCount", { count: target.lessonCount })}
            </Typography>
            <Typography variant="body2" sx={{ mt: 2 }}>
              {t("library.deleteCourseMaterials")}
            </Typography>
          </>
        )}
        {deletion.isError && (
          <Alert severity="error" sx={{ mt: 1.5 }}>
            {apiErrorMessage(deletion.error, t)}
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
