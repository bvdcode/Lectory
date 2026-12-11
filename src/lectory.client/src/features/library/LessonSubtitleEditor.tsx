import SubtitlesOutlinedIcon from "@mui/icons-material/SubtitlesOutlined";
import { Alert, Autocomplete, Button, Stack, TextField } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { ApiError } from "../../shared/apiRequest";
import { languages } from "../../shared/i18n/languagePreference";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import SubtitleTrackList from "./SubtitleTrackList";
import {
  importSubtitles,
  replaceSubtitleTrack,
  subtitleKey,
  useLessonSubtitles,
  type SubtitleTrack,
} from "./subtitleApi";

export default function LessonSubtitleEditor({
  user,
  lesson,
  token,
}: {
  user: string;
  lesson: string;
  token: string;
}) {
  const { t, i18n } = useTranslation();
  const input = useRef<HTMLInputElement>(null);
  const replacement = useRef<SubtitleTrack | null>(null);
  const [removing, setRemoving] = useState<SubtitleTrack | null>(null);
  const [language, setLanguage] = useState(
    i18n.resolvedLanguage ?? i18n.language,
  );
  const [dragging, setDragging] = useState(false);
  const client = useQueryClient();
  const tracks = useLessonSubtitles(user, lesson);
  const upload = useMutation({
    mutationFn: ({
      file,
      track,
    }: {
      file: File;
      track: SubtitleTrack | null;
    }) =>
      track
        ? replaceSubtitleTrack(lesson, token, track, file)
        : importSubtitles(lesson, token, language, file),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: subtitleKey(user, lesson) }),
  });
  const busy = upload.isPending || Boolean(removing);
  const canUpload = !busy && language.trim().length > 0;

  function select(file?: File, track: SubtitleTrack | null = null) {
    if (file && (track ? !busy : canUpload)) {
      upload.mutate({ file, track });
    }
  }

  function pick(track: SubtitleTrack | null) {
    replacement.current = track;
    input.current?.click();
  }

  return (
    <Stack
      component="section"
      aria-label={t("library.subtitles.title")}
      spacing={1}
      onDragOver={(event) => {
        if (canUpload && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          event.dataTransfer.dropEffect = "copy";
          setDragging(true);
        }
      }}
      onDragLeave={(event) => {
        if (!(
          event.relatedTarget instanceof Node &&
          event.currentTarget.contains(event.relatedTarget)
        )) {
          setDragging(false);
        }
      }}
      onDrop={(event) => {
        event.preventDefault();
        setDragging(false);
        select(event.dataTransfer.files[0]);
      }}
      sx={
        dragging
          ? {
              outline: "1px dashed",
              outlineColor: "primary.main",
              outlineOffset: 4,
              borderRadius: 1,
            }
          : undefined
      }
    >
      <Stack
        direction={{ xs: "column", sm: "row" }}
        spacing={1}
        sx={{ alignItems: { xs: "stretch", sm: "center" } }}
      >
        <Autocomplete
          freeSolo
          size="small"
          options={languages}
          inputValue={language}
          onInputChange={(_, value) => setLanguage(value)}
          disabled={busy}
          sx={{ minWidth: { sm: 185 } }}
          renderInput={(params) => (
            <TextField {...params} label={t("library.subtitles.language")} />
          )}
        />
        <Button
          type="button"
          size="small"
          startIcon={<SubtitlesOutlinedIcon />}
          loading={upload.isPending && upload.variables?.track === null}
          disabled={!canUpload}
          onClick={() => pick(null)}
        >
          {t("library.subtitles.import")}
        </Button>
      </Stack>
      {tracks.data && tracks.data.length > 0 && (
        <SubtitleTrackList
          tracks={tracks.data}
          disabled={busy}
          onReplace={pick}
          onDelete={setRemoving}
        />
      )}
      <input
        hidden
        type="file"
        ref={input}
        accept=".srt,.vtt"
        aria-label={t("library.subtitles.import")}
        onChange={(event) => {
          select(event.target.files?.[0], replacement.current);
          replacement.current = null;
          event.target.value = "";
        }}
      />
      {upload.error && (
        <Alert severity="error">
          {upload.error instanceof ApiError && upload.error.status === 400
            ? t("library.subtitles.invalid")
            : apiErrorMessage(upload.error, t)}
        </Alert>
      )}
      {removing && (
        <DeleteLibraryItemDialog
          collection="subtitles"
          lessonId={lesson}
          track={removing}
          item={{ id: removing.fingerprint, title: removing.name }}
          userId={user}
          requestToken={token}
          onClose={() => setRemoving(null)}
          onDeleted={() => setRemoving(null)}
        />
      )}
    </Stack>
  );
}
