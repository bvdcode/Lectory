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
import { deleteItem, libraryQueryKey } from "./libraryApi";

export default function DeleteLibraryItemDialog({
  item,
  collection,
  userId,
  requestToken,
  onClose,
  onDeleted,
}: {
  item: { id: string; title: string };
  collection: "categories" | "lessons";
  userId: string;
  requestToken: string;
  onClose: () => void;
  onDeleted: () => void;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const titleId = useId();
  const deletion = useMutation({
    mutationFn: () => deleteItem(collection, item.id, requestToken),
    onSuccess: () => {
      onDeleted();
      void queryClient.invalidateQueries({ queryKey: libraryQueryKey(userId) });
    },
  });
  const conflict =
    collection === "categories" &&
    deletion.error instanceof ApiError &&
    deletion.error.status === 409;
  return (
    <Dialog
      open
      onClose={deletion.isPending ? undefined : onClose}
      aria-labelledby={titleId}
    >
      <DialogTitle id={titleId}>
        {t(
          collection === "categories"
            ? "library.deleteCategory"
            : "library.deleteLesson",
        )}
      </DialogTitle>
      <DialogContent dividers>
        <Typography sx={{ overflowWrap: "anywhere" }}>{item.title}</Typography>
        {deletion.isError && (
          <Alert severity="error" sx={{ mt: 1.5 }}>
            {conflict
              ? t("library.categoryNotEmpty")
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
