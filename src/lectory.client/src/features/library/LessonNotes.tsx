import EditOutlined from "@mui/icons-material/EditOutlined";
import {
  Alert,
  Button,
  IconButton,
  Link,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { useLocation } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { newGuid } from "../../shared/newGuid";
import { formatVideoTime } from "./formatVideoTime";
import LessonNoteActions from "./LessonNoteActions";
import NoteField from "./LessonNoteField";
import { noteActionPosition, revealEditAction } from "./libraryEditAction";
import { noteHash } from "./libraryRoutes";
import {
  deleteNote,
  notesKey,
  readNotes,
  saveNote,
  type LessonNote,
} from "./studyApi";

type Draft = { id: string; text: string; atMs: number; revision?: string };

function noteTime(atMs: number) {
  return atMs >= 1000 ? formatVideoTime(atMs) : undefined;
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
  const { hash } = useLocation();
  const focusedHash = useRef("");
  const composer = useRef<HTMLTextAreaElement>(null);
  const [draft, setDraft] = useState<Draft | null>(null);
  const key = notesKey(user, lesson);
  const notes = useQuery({
    queryKey: key,
    queryFn: ({ signal }) => readNotes(lesson, signal),
  });
  useEffect(() => {
    if (!hash) {
      focusedHash.current = "";
    }
    if (
      hash !== focusedHash.current &&
      notes.data?.some((note) => noteHash(note.id) === hash)
    ) {
      focusedHash.current = hash;
      const note = document.getElementById(hash.slice(1));
      note?.scrollIntoView({ block: "nearest" });
      note?.focus({ preventScroll: true });
    }
  }, [hash, notes.data]);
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
        timecode={draft && !editing ? noteTime(draft.atMs) : undefined}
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
          id={noteHash(note.id).slice(1)}
          tabIndex={-1}
          sx={(theme) => ({
            position: "relative",
            borderTop: 1,
            borderColor: "divider",
            pt: 1,
            "&:target": { borderColor: "primary.main" },
            ...revealEditAction(theme),
          })}
        >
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
                {noteTime(note.atMs) && (
                  <Link
                    component="button"
                    type="button"
                    variant="caption"
                    color="text.secondary"
                    underline="hover"
                    dir="ltr"
                    onClick={() => seek(note.atMs)}
                    sx={{
                      marginInlineStart: 1,
                      verticalAlign: "baseline",
                      fontVariantNumeric: "tabular-nums",
                    }}
                  >
                    {noteTime(note.atMs)}
                  </Link>
                )}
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
