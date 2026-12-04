import AddOutlined from "@mui/icons-material/AddOutlined";
import EditOutlined from "@mui/icons-material/EditOutlined";
import {
  Alert,
  Button,
  Divider,
  IconButton,
  Box,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type RefObject, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { newGuid } from "../../shared/newGuid";
import {
  deleteNote,
  notesKey,
  readNotes,
  saveNote,
  type LessonNote,
} from "./studyApi";

type Draft = { id: string; text: string; atMs: number; revision?: string };
function clock(ms: number) {
  const seconds = Math.floor(ms / 1000);
  const hours = Math.floor(seconds / 3600);
  return [
    ...(hours ? [String(hours)] : []),
    String(Math.floor((seconds % 3600) / 60)).padStart(hours ? 2 : 1, "0"),
    String(seconds % 60).padStart(2, "0"),
  ].join(":");
}
export default function LessonNotes({
  user,
  lesson,
  token,
  videoRef,
}: {
  user: string;
  lesson: string;
  token: string;
  videoRef: RefObject<HTMLVideoElement | null>;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const [draft, setDraft] = useState<Draft | null>(null);
  const [removing, setRemoving] = useState(false);
  const key = notesKey(user, lesson);
  const notes = useQuery({
    queryKey: key,
    queryFn: ({ signal }) => readNotes(lesson, signal),
  });
  const change = useMutation({
    mutationFn: async (data: { save: Draft } | { remove: LessonNote }) => {
      if ("save" in data) {
        await saveNote(lesson, token, {
          ...data.save,
          text: data.save.text.trim(),
        });
      } else {
        await deleteNote(lesson, token, data.remove);
      }
    },
    onSuccess: async () => {
      setDraft(null);
      setRemoving(false);
      await client.invalidateQueries({ queryKey: key });
    },
  });
  function edit(next: Draft) {
    change.reset();
    setRemoving(false);
    setDraft(next);
  }
  function submit(e: FormEvent) {
    e.preventDefault();
    if (draft?.text.trim() && !change.isPending) {
      change.mutate({ save: draft });
    }
  }
  function seek(at: number) {
    const video = videoRef.current;
    if (video && Number.isFinite(video.duration)) {
      video.currentTime = Math.min(video.duration, at / 1000);
      video.focus();
    }
  }
  return (
    <Stack
      component="section"
      spacing={1.5}
      sx={{
        bgcolor: "background.paper",
        border: 1,
        borderColor: "divider",
        borderRadius: 2,
        p: { xs: 1.5, sm: 2 },
        minWidth: 0,
      }}
    >
      <Stack
        direction="row"
        useFlexGap
        spacing={1}
        sx={{
          flexWrap: "wrap",
          alignItems: "center",
          justifyContent: "space-between",
        }}
      >
        <Typography component="h2" variant="h6">
          {t("study.notes")}
        </Typography>
        {!draft && (
          <Button
            size="small"
            startIcon={<AddOutlined />}
            onClick={() =>
              edit({
                id: newGuid(),
                atMs: Math.round((videoRef.current?.currentTime ?? 0) * 1000),
                text: "",
              })
            }
          >
            {t("study.addNote")}
          </Button>
        )}
      </Stack>
      {notes.error && (
        <Alert
          severity="error"
          action={
            <Button onClick={() => void notes.refetch()}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(notes.error, t)}
        </Alert>
      )}
      {draft && (
        <Box component="form" onSubmit={submit} sx={{ pt: 1 }}>
          <Stack spacing={1.25}>
            <TextField
              size="small"
              multiline
              minRows={2}
              autoFocus
              label={t("study.note")}
              value={draft.text}
              disabled={change.isPending}
              onChange={(e) => setDraft({ ...draft, text: e.target.value })}
              slotProps={{ htmlInput: { maxLength: 4000 } }}
            />
            {change.error && (
              <Alert severity="error">{apiErrorMessage(change.error, t)}</Alert>
            )}
            <Stack
              direction="row"
              useFlexGap
              spacing={1}
              sx={{ alignItems: "center", flexWrap: "wrap" }}
            >
              <Typography
                variant="caption"
                dir="ltr"
                sx={{ color: "text.secondary", marginInlineEnd: "auto" }}
              >
                {clock(draft.atMs)}
              </Typography>
              <Button
                size="small"
                onClick={() => {
                  setDraft(null);
                  setRemoving(false);
                }}
                disabled={change.isPending}
              >
                {t("common.cancel")}
              </Button>
              <Button
                size="small"
                variant="contained"
                type="submit"
                disabled={!draft.text.trim() || change.isPending}
              >
                {t("common.save")}
              </Button>
            </Stack>
            {draft.revision && (
              <>
                <Divider />
                <Button
                  size="small"
                  color="error"
                  disabled={change.isPending}
                  sx={{ alignSelf: "flex-start" }}
                  onClick={() => {
                    if (removing && draft.revision) {
                      change.mutate({
                        remove: { ...draft, revision: draft.revision },
                      });
                    } else {
                      setRemoving(true);
                    }
                  }}
                >
                  {t(removing ? "study.confirmDeleteNote" : "study.deleteNote")}
                </Button>
              </>
            )}
          </Stack>
        </Box>
      )}
      {notes.data
        ?.filter((n) => n.id !== draft?.id)
        .map((note) => (
          <Stack
            key={note.id}
            direction="row"
            spacing={1}
            sx={{
              alignItems: "flex-start",
              borderTop: 1,
              borderColor: "divider",
              pt: 1,
            }}
          >
            <Button size="small" dir="ltr" onClick={() => seek(note.atMs)}>
              {clock(note.atMs)}
            </Button>
            <Typography
              variant="body2"
              sx={{
                flex: 1,
                minWidth: 0,
                py: 0.75,
                whiteSpace: "pre-wrap",
                overflowWrap: "anywhere",
              }}
            >
              <bdi>{note.text}</bdi>
            </Typography>
            {!draft && (
              <Tooltip title={t("study.editNote")}>
                <IconButton
                  size="small"
                  aria-label={t("study.editNote")}
                  onClick={() => edit(note)}
                >
                  <EditOutlined fontSize="small" />
                </IconButton>
              </Tooltip>
            )}
          </Stack>
        ))}
    </Stack>
  );
}
