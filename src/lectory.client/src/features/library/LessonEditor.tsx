import {
  Alert,
  Button,
  Paper,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { libraryQueryKey, saveItem, type Lesson } from "./libraryApi";
import LessonEditorResources from "./LessonEditorResources";
import LessonVideoActions from "./LessonVideoActions";
import ContentWarningSwitch from "./ContentWarningSwitch";
import { useLessonSubtitles } from "./subtitleApi";
import VideoUploadProgress from "./VideoUploadProgress";
import {
  uploadLesson,
  validVideo,
  videoAccept,
  videoUploadRejection,
} from "./uploadLesson";

type Props = {
  courseId: string;
  userId: string;
  token: string;
  lesson?: Lesson;
  initialFile?: File;
  onClose: () => void;
  onSaved: (id: string) => void;
  onDelete?: () => void;
};

function fileTitle(file?: File) {
  const name = file?.name.replace(/\.[^.]+$/, "");
  return name?.replace(/_+/g, " ").trim().slice(0, 120) ?? "";
}

export default function LessonEditor({
  courseId,
  userId,
  token,
  lesson,
  initialFile,
  onClose,
  onSaved,
  onDelete,
}: Props) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [file, setFile] = useState(initialFile);
  const [title, setTitle] = useState(lesson?.title ?? fileTitle(initialFile));
  const [description, setDescription] = useState(lesson?.description ?? "");
  const [hasSensitiveContent, setHasSensitiveContent] = useState(
    lesson?.hasSensitiveContent ?? false,
  );
  const [error, setError] = useState("");
  const [videoRejected, setVideoRejected] = useState(false);
  const [offset, setOffset] = useState<number | null>(null);
  const [busy, setBusy] = useState(false);
  const [paused, setPaused] = useState(false);
  const controller = useRef<AbortController | null>(null);
  const input = useRef<HTMLInputElement>(null);
  useEffect(() => () => controller.current?.abort(), []);
  const hasMedia = Boolean(file || lesson?.videoPath);
  const ready = Boolean(title.trim() && (hasMedia || description.trim()));
  const existingVideo = Boolean(lesson?.videoPath && !lesson.isAudio);
  const subtitles = useLessonSubtitles(userId, lesson?.id ?? "", existingVideo);

  function select(next?: File) {
    if (!next) {
      return;
    }
    if (!validVideo(next)) {
      setError(t("library.invalidLessonMedia"));
      return;
    }
    if (!lesson && (!title.trim() || title === fileTitle(file))) {
      setTitle(fileTitle(next));
    }
    setFile(next);
    setVideoRejected(false);
    setOffset(null);
    setPaused(false);
    setError("");
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (controller.current || videoRejected || !ready) {
      return;
    }
    const active = new AbortController();
    controller.current = active;
    setBusy(true);
    setPaused(false);
    setError("");
    try {
      let id: string;
      if (file) {
        id = await uploadLesson({
          file,
          title,
          description,
          hasSensitiveContent,
          courseId,
          userId,
          token,
          lessonId: lesson?.id,
          previousPath: lesson?.videoPath,
          signal: active.signal,
          onProgress: setOffset,
        });
      } else {
        const result = await saveItem(
          "lessons",
          token,
          {
            title: title.trim(),
            description: description.trim(),
            hasSensitiveContent,
            categoryId: courseId,
            videoPath: lesson?.videoPath ?? null,
          },
          lesson?.id,
        );
        id = result.id;
      }
      await queryClient.invalidateQueries({
        queryKey: libraryQueryKey(userId),
      });
      onSaved(id);
    } catch (failure) {
      if (active.signal.aborted) {
        setPaused(true);
      } else if (failure instanceof Error) {
        const rejection = file ? await videoUploadRejection(failure) : null;
        if (rejection) {
          setVideoRejected(true);
          setOffset(null);
        }
        setError(rejection ? t(rejection) : apiErrorMessage(failure, t));
      }
    } finally {
      controller.current = null;
      setBusy(false);
    }
  }

  const percent = file && offset !== null ? offset / file.size : 0;
  const videoAction = t(
    hasMedia ? "library.replaceLessonMedia" : "library.chooseLessonMedia",
  );
  const uploadLabel = file?.name.toLowerCase().endsWith(".m4a")
    ? "library.uploadLessonMedia"
    : "library.uploadVideo";
  const save = !videoRejected && (
    <Button
      type="submit"
      size={lesson ? "small" : "medium"}
      variant="contained"
      disabled={busy || !ready}
    >
      {t(
        paused || (error && offset !== null)
          ? "library.resumeUpload"
          : lesson || !file
            ? "common.save"
            : uploadLabel,
      )}
    </Button>
  );
  const cancel =
    busy && file ? (
      <Button
        size={lesson ? "small" : "medium"}
        onClick={() => controller.current?.abort()}
      >
        {t("library.pauseUpload")}
      </Button>
    ) : (
      <Button
        size={lesson ? "small" : "medium"}
        disabled={busy}
        onClick={onClose}
      >
        {t("common.cancel")}
      </Button>
    );
  return (
    <Paper
      component="form"
      onSubmit={submit}
      variant="outlined"
      sx={{ p: { xs: 2, sm: 3 } }}
    >
      <Stack spacing={2}>
        <Typography component="h2" variant="h6">
          {t(lesson ? "library.editLesson" : "library.addLesson")}
        </Typography>
        <Stack
          direction="row"
          useFlexGap
          spacing={1}
          sx={{ alignItems: "center", justifyContent: "space-between" }}
        >
          <LessonVideoActions
            videoAction={videoAction}
            compact={Boolean(lesson)}
            busy={busy}
            onChoose={() => input.current?.click()}
            onDelete={onDelete}
          />
          <input
            hidden
            ref={input}
            aria-label={videoAction}
            type="file"
            accept={videoAccept}
            onChange={(event) => {
              select(event.target.files?.[0]);
              event.target.value = "";
            }}
          />
          {lesson && (
            <Stack direction="row" spacing={0.5} sx={{ flexShrink: 0 }}>
              {cancel}
              {save}
            </Stack>
          )}
        </Stack>
        {file && (
          <Typography
            variant="body2"
            color="text.secondary"
            dir="auto"
            sx={{ overflowWrap: "anywhere" }}
          >
            {file.name}
          </Typography>
        )}
        {file &&
          existingVideo &&
          !videoRejected &&
          subtitles.data?.length !== 0 && (
            <Alert severity="warning">
              {t("library.subtitles.replaceWarning")}
            </Alert>
          )}
        <TextField
          label={t("library.title")}
          autoFocus
          value={title}
          required
          disabled={busy}
          onChange={(event) => setTitle(event.target.value)}
          slotProps={{ htmlInput: { maxLength: 120 } }}
        />
        <TextField
          label={t(hasMedia ? "library.description" : "library.textLessonBody")}
          value={description}
          multiline
          minRows={2}
          required={!hasMedia}
          disabled={busy}
          onChange={(event) => setDescription(event.target.value)}
        />
        <ContentWarningSwitch
          checked={hasSensitiveContent}
          onChange={setHasSensitiveContent}
          disabled={busy}
        />
        {lesson && (
          <LessonEditorResources
            user={userId}
            lesson={lesson}
            token={token}
            busy={busy}
            replacingMedia={Boolean(file)}
          />
        )}
        {error && <Alert severity="error">{error}</Alert>}
        {offset !== null && file && <VideoUploadProgress percent={percent} />}
        {!lesson && (
          <Stack
            direction="row"
            useFlexGap
            spacing={1}
            sx={{ flexWrap: "wrap" }}
          >
            {save}
            {cancel}
          </Stack>
        )}
      </Stack>
    </Paper>
  );
}
