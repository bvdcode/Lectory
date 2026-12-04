import FileUploadOutlined from "@mui/icons-material/FileUploadOutlined";
import {
  Alert,
  Box,
  Button,
  LinearProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  libraryQueryKey,
  readCourses,
  saveItem,
  type Lesson,
} from "./libraryApi";
import { uploadLesson, validVideo, videoAccept } from "./uploadLesson";

type Props = {
  courseId: string;
  userId: string;
  token: string;
  lesson?: Lesson;
  initialFile?: File;
  onClose: () => void;
  onSaved: (id: string) => void;
};

function fileTitle(file?: File) {
  return (
    file?.name
      .replace(/\.[^.]+$/, "")
      .replace(/[_]+/g, " ")
      .trim()
      .slice(0, 120) ?? ""
  );
}

export default function LessonEditor({
  courseId,
  userId,
  token,
  lesson,
  initialFile,
  onClose,
  onSaved,
}: Props) {
  const { t, i18n } = useTranslation();
  const queryClient = useQueryClient();
  const [file, setFile] = useState(initialFile);
  const [title, setTitle] = useState(lesson?.title ?? fileTitle(initialFile));
  const [description, setDescription] = useState(lesson?.description ?? "");
  const [destination, setDestination] = useState(courseId);
  const [error, setError] = useState("");
  const [offset, setOffset] = useState<number | null>(null);
  const [busy, setBusy] = useState(false);
  const [paused, setPaused] = useState(false);
  const controller = useRef<AbortController | null>(null);
  const input = useRef<HTMLInputElement>(null);
  const courses = useQuery({
    queryKey: libraryQueryKey(userId, "categories"),
    queryFn: ({ signal }) => readCourses(signal),
    enabled: Boolean(lesson),
  });
  useEffect(() => () => controller.current?.abort(), []);

  function select(next?: File) {
    if (!next) {
      return;
    }
    if (!validVideo(next)) {
      setError(t("library.invalidVideo"));
      return;
    }
    if (!lesson && (!title.trim() || title === fileTitle(file))) {
      setTitle(fileTitle(next));
    }
    setFile(next);
    setOffset(null);
    setPaused(false);
    setError("");
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (controller.current || !title.trim()) {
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
          courseId: destination,
          userId,
          token,
          lessonId: lesson?.id,
          previousPath: lesson?.videoPath,
          signal: active.signal,
          onProgress: setOffset,
        });
      } else if (lesson?.videoPath) {
        const result = await saveItem(
          "lessons",
          token,
          {
            title: title.trim(),
            description: description.trim(),
            categoryId: destination,
            videoPath: lesson.videoPath,
          },
          lesson.id,
        );
        id = result.id;
      } else {
        return;
      }
      await queryClient.invalidateQueries({
        queryKey: libraryQueryKey(userId),
      });
      onSaved(id);
    } catch (failure) {
      if (active.signal.aborted) {
        setPaused(true);
      } else if (failure instanceof Error) {
        setError(apiErrorMessage(failure, t));
      }
    } finally {
      controller.current = null;
      setBusy(false);
    }
  }

  const percent = file && offset !== null ? offset / file.size : 0;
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
          direction={{ xs: "column", sm: "row" }}
          useFlexGap
          spacing={1}
          sx={{ alignItems: { sm: "center" } }}
        >
          <Button
            variant="outlined"
            startIcon={<FileUploadOutlined />}
            disabled={busy}
            onClick={() => input.current?.click()}
          >
            {t(file || lesson ? "library.replaceVideo" : "library.chooseVideo")}
          </Button>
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
          <input
            hidden
            ref={input}
            aria-label={t("library.videoFile")}
            type="file"
            accept={videoAccept}
            onChange={(event) => {
              select(event.target.files?.[0]);
              event.target.value = "";
            }}
          />
        </Stack>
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
          label={t("library.description")}
          value={description}
          multiline
          minRows={2}
          disabled={busy}
          onChange={(event) => setDescription(event.target.value)}
          slotProps={{ htmlInput: { maxLength: 2000 } }}
        />
        {lesson && courses.data && courses.data.length > 1 && (
          <TextField
            select
            label={t("library.course")}
            value={destination}
            onChange={(event) => setDestination(event.target.value)}
            disabled={busy}
          >
            {courses.data.map((course) => (
              <MenuItem key={course.id} value={course.id}>
                {course.title}
              </MenuItem>
            ))}
          </TextField>
        )}
        {error && <Alert severity="error">{error}</Alert>}
        {offset !== null && file && (
          <Stack direction="row" spacing={2} sx={{ alignItems: "center" }}>
            <Box sx={{ flex: 1 }}>
              <LinearProgress
                variant="determinate"
                aria-label={t("library.videoFile")}
                value={percent * 100}
              />
            </Box>
            <Typography variant="body2">
              {new Intl.NumberFormat(i18n.language, {
                style: "percent",
              }).format(percent)}
            </Typography>
          </Stack>
        )}
        <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: "wrap" }}>
          <Button
            type="submit"
            variant="contained"
            disabled={busy || !title.trim() || (!file && !lesson)}
          >
            {t(
              paused || (error && offset !== null)
                ? "library.resumeUpload"
                : lesson
                  ? "common.save"
                  : "library.uploadVideo",
            )}
          </Button>
          {busy && file ? (
            <Button onClick={() => controller.current?.abort()}>
              {t("library.pauseUpload")}
            </Button>
          ) : (
            <Button disabled={busy} onClick={onClose}>
              {t("common.cancel")}
            </Button>
          )}
        </Stack>
      </Stack>
    </Paper>
  );
}
