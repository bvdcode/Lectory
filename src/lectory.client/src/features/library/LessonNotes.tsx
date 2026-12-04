import EditOutlined from "@mui/icons-material/EditOutlined";
import {
  Alert,
  Button,
  IconButton,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRef, useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { newGuid } from "../../shared/newGuid";
import LessonNoteActions from "./LessonNoteActions";
import NoteField from "./LessonNoteField";
import { noteActionPosition, revealEditAction } from "./libraryEditAction";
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
  const composer = useRef<HTMLTextAreaElement>(null);
  const [draft, setDraft] = useState<Draft | null>(null);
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
      await client.invalidateQueries({ queryKey: key });
      setDraft(document.activeElement === composer.current ? newDraft() : null);
    },
  });

  function edit(next: Draft | null) {
    if (!change.isPending) {
      change.reset();
      setDraft(next);
    }
  }

  function finishDraft() {
    if (!draft || change.isPending) {
      return;
    }
    const text = draft.text.trim();
    const savedText = notes.data?.find((note) => note.id === draft.id)?.text;
    if (text && text !== savedText) {
      change.mutate({ save: draft });
    } else {
      edit(null);
    }
  }

  function newDraft(): Draft {
    return {
      id: newGuid(),
      atMs: Math.round((videoRef.current?.currentTime ?? 0) * 1000),
      text: "",
    };
  }

  function startDraft() {
    if (!draft && !change.isPending) {
      const next = newDraft();
      setDraft((current) => current ?? next);
    }
  }

  function updateDraft(text: string) {
    const initial = draft ?? newDraft();
    setDraft((current) => ({ ...(current ?? initial), text }));
  }

  function seek(at: number) {
    const video = videoRef.current;
    if (video && Number.isFinite(video.duration)) {
      video.currentTime = Math.min(video.duration, at / 1000);
      video.focus();
    }
  }

  const editing = Boolean(draft?.revision);
  const saveError = change.error && (
    <Alert severity="error">{apiErrorMessage(change.error, t)}</Alert>
  );

  return (
    <Stack
      component="section"
      aria-label={t("study.notes")}
      spacing={1}
      sx={{ minWidth: 0 }}
    >
      <NoteField
        label={t("study.note")}
        inputRef={composer}
        placeholder={t("study.addNote")}
        text={editing ? "" : (draft?.text ?? "")}
        timecode={draft && !editing ? clock(draft.atMs) : undefined}
        readOnly={editing || change.isPending}
        onChange={updateDraft}
        onFocus={startDraft}
        onSave={editing ? undefined : finishDraft}
        onCancel={editing ? undefined : () => edit(newDraft())}
      >
        {!editing && saveError}
      </NoteField>
      {notes.error && (
        <Alert
          severity="error"
          action={
            <Button size="small" onClick={() => void notes.refetch()}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(notes.error, t)}
        </Alert>
      )}
      {notes.data?.map((note) => (
        <Stack
          key={note.id}
          direction="row"
          spacing={1}
          sx={(theme) => ({
            position: "relative",
            alignItems: "flex-start",
            borderTop: 1,
            borderColor: "divider",
            pt: 1,
            ...revealEditAction(theme),
          })}
        >
          <Button
            size="small"
            dir="ltr"
            sx={{ minWidth: 0, px: 0.75 }}
            onClick={() => seek(note.atMs)}
          >
            {clock(note.atMs)}
          </Button>
          {editing && draft?.id === note.id ? (
            <NoteField
              label={t("study.editNote")}
              text={draft.text}
              readOnly={change.isPending}
              autoFocus
              inline
              onChange={updateDraft}
              onSave={finishDraft}
              onCancel={() => edit(null)}
              actions={
                <LessonNoteActions
                  disabled={change.isPending}
                  onCancel={() => edit(null)}
                  onDelete={() => change.mutate({ remove: note })}
                />
              }
            >
              {saveError}
            </NoteField>
          ) : (
            <>
              <Typography
                variant="body2"
                sx={{
                  flex: 1,
                  minWidth: 0,
                  py: 0.5,
                  whiteSpace: "pre-wrap",
                  overflowWrap: "anywhere",
                }}
              >
                <bdi>{note.text}</bdi>
              </Typography>
              <Tooltip title={t("study.editNote")}>
                <IconButton
                  size="small"
                  data-edit-action
                  aria-label={t("study.editNote")}
                  sx={{
                    ...noteActionPosition,
                    visibility:
                      editing || draft?.text.trim() || change.isPending
                        ? "hidden"
                        : undefined,
                  }}
                  onClick={() => edit(note)}
                >
                  <EditOutlined fontSize="small" />
                </IconButton>
              </Tooltip>
            </>
          )}
        </Stack>
      ))}
    </Stack>
  );
}
