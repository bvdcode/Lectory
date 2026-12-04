import {
  Alert,
  Autocomplete,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Stack,
  TextField,
} from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { fetchApi } from "../../shared/apiRequest";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import type { Block, Lesson } from "./libraryApi";
export default function CourseBlockEditor({
  course,
  block,
  lessons,
  position,
  token,
  close,
  refresh,
}: {
  course: string;
  block?: Block;
  lessons: Lesson[];
  position: number;
  token: string;
  close: () => void;
  refresh: () => Promise<void>;
}) {
  const { t } = useTranslation();
  const [name, setName] = useState(block?.title ?? "");
  const [order, setOrder] = useState(block?.position ?? position);
  const [members, setMembers] = useState(
    lessons.filter((l) => block && l.blockId === block.id),
  );
  const [confirm, setConfirm] = useState(false);
  const write = useMutation({
    mutationFn: async (remove: boolean) => {
      await fetchApi(
        "/api/library/categories/" +
          course +
          "/blocks" +
          (block ? "/" + block.id : ""),
        {
          method: remove ? "DELETE" : block ? "PUT" : "POST",
          headers: {
            "X-CSRF-Token": token,
            "Content-Type": "application/json",
          },
          body: remove
            ? undefined
            : JSON.stringify({
                title: name.trim(),
                position: order,
                lessonIds: members.map((l) => l.id),
              }),
        },
      );
      await refresh();
      close();
    },
  });
  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      onClose={write.isPending ? undefined : close}
    >
      <DialogTitle>{t(block ? "quiz.editBlock" : "quiz.addBlock")}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <TextField
            autoFocus
            label={t("library.title")}
            value={name}
            onChange={(e) => setName(e.target.value)}
            slotProps={{ htmlInput: { maxLength: 120 } }}
          />
          <TextField
            type="number"
            label={t("quiz.position")}
            value={order || ""}
            onChange={(e) => setOrder(Number(e.target.value))}
            slotProps={{ htmlInput: { min: 1, max: 10000 } }}
          />
          <Autocomplete
            multiple
            options={lessons}
            value={members}
            getOptionLabel={(l) => l.title}
            isOptionEqualToValue={(a, b) => a.id === b.id}
            onChange={(_, v) => setMembers(v)}
            renderInput={(p) => <TextField {...p} label={t("study.lessons")} />}
          />
          {block && (
            <>
              <Divider />
              <Button
                color="error"
                sx={{ alignSelf: "start" }}
                disabled={write.isPending}
                onClick={() =>
                  confirm ? write.mutate(true) : setConfirm(true)
                }
              >
                {t(confirm ? "study.confirmDeleteNote" : "library.delete")}
              </Button>
            </>
          )}
          {write.error && (
            <Alert severity="error">{apiErrorMessage(write.error, t)}</Alert>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={close} disabled={write.isPending}>
          {t("common.cancel")}
        </Button>
        <Button
          variant="contained"
          disabled={
            !name.trim() ||
            !Number.isInteger(order) ||
            order < 1 ||
            order > 10000 ||
            write.isPending
          }
          onClick={() => write.mutate(false)}
        >
          {t("common.save")}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
