import SubtitlesOutlinedIcon from "@mui/icons-material/SubtitlesOutlined";
import {
  Alert,
  Autocomplete,
  Button,
  Chip,
  Stack,
  TextField,
} from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { ApiError } from "../../shared/apiRequest";
import { languages } from "../../shared/i18n/languagePreference";
import {
  importSubtitles,
  subtitleKey,
  useLessonSubtitles,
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
  const [language, setLanguage] = useState(
    i18n.resolvedLanguage ?? i18n.language,
  );
  const [dragging, setDragging] = useState(false);
  const client = useQueryClient();
  const tracks = useLessonSubtitles(user, lesson);
  const upload = useMutation({
    mutationFn: (file: File) => importSubtitles(lesson, token, language, file),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: subtitleKey(user, lesson) }),
  });
  const canUpload = !upload.isPending && language.trim().length > 0;

  function select(file?: File) {
    if (file && canUpload) {
      upload.mutate(file);
    }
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
          disabled={upload.isPending}
          sx={{ minWidth: { sm: 185 } }}
          renderInput={(params) => (
            <TextField {...params} label={t("library.subtitles.language")} />
          )}
        />
        <Button
          type="button"
          size="small"
          startIcon={<SubtitlesOutlinedIcon />}
          loading={upload.isPending}
          disabled={!canUpload}
          onClick={() => input.current?.click()}
        >
          {t("library.subtitles.import")}
        </Button>
      </Stack>
      {tracks.data && tracks.data.length > 0 && (
        <Stack
          direction="row"
          useFlexGap
          spacing={0.5}
          sx={{ flexWrap: "wrap" }}
        >
          {tracks.data.map((track) => (
            <Chip
              key={`${track.language}/${track.fingerprint}`}
              label={`${track.language} · ${track.name}`}
              title={track.name}
              size="small"
              sx={{ maxWidth: "100%" }}
            />
          ))}
        </Stack>
      )}
      <input
        hidden
        type="file"
        ref={input}
        accept=".srt,.vtt"
        aria-label={t("library.subtitles.import")}
        onChange={(event) => {
          select(event.target.files?.[0]);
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
    </Stack>
  );
}
