import {
  Alert,
  Autocomplete,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  TextField,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import CourseFields from "./CourseFields";
import { courseCoverInput, type CourseCoverEdit } from "./courseCoverEdit";
import {
  courseCoverUrl,
  libraryQueryKey,
  readCourses,
  readMediaFiles,
  saveItem,
  type Course,
  type Lesson,
} from "./libraryApi";

type Item =
  | { kind: "course"; category?: Course }
  | { kind: "lesson"; categoryId: string; lesson?: Lesson };

export default function LibraryItemEditor({
  item,
  onClose,
  onSaved,
  userId,
  requestToken,
}: {
  item: Item;
  onClose: () => void;
  onSaved: (id: string) => void;
  userId: string;
  requestToken: string;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const titleId = useId();
  const existing = item.kind === "course" ? item.category : item.lesson;
  const isLesson = item.kind === "lesson";
  const editedCourse = item.kind === "course" ? item.category : undefined;
  const [author, setAuthor] = useState(editedCourse?.authorName ?? "");
  const [cover, setCover] = useState<CourseCoverEdit>({ kind: "keep" });
  const [title, setTitle] = useState(existing?.title ?? "");
  const [categoryId, setCategoryId] = useState(
    item.kind === "lesson" ? item.categoryId : "",
  );
  const [videoPath, setVideoPath] = useState(
    item.kind === "lesson" ? (item.lesson?.videoPath ?? null) : null,
  );
  const media = useQuery({
    queryKey: libraryQueryKey(userId, "files"),
    queryFn: ({ signal }) => readMediaFiles(signal),
    enabled: isLesson,
    refetchOnMount: "always",
    retry: false,
  });
  const categories = useQuery({
    queryKey: libraryQueryKey(userId, "categories"),
    queryFn: ({ signal }) => readCourses(signal),
    enabled: isLesson && existing !== undefined,
  });

  const save = useMutation({
    mutationFn: async (description: string) => {
      const details = { title: title.trim(), description };
      if (item.kind === "course") {
        return saveItem(
          "categories",
          requestToken,
          {
            ...details,
            authorName: author.trim(),
            ...(await courseCoverInput(cover)),
          },
          item.category?.id,
        );
      }
      if (videoPath === null) {
        throw new Error("A video file is required for a lesson");
      }
      return saveItem(
        "lessons",
        requestToken,
        { ...details, categoryId, videoPath },
        item.lesson?.id,
      );
    },
    onSuccess: async ({ id }) => {
      await queryClient.invalidateQueries({
        queryKey: libraryQueryKey(userId),
      });
      onSaved(id);
    },
  });
  const dialogTitle =
    item.kind === "course"
      ? existing
        ? "library.editCourse"
        : "library.addCourse"
      : existing
        ? "library.editLesson"
        : "library.addLesson";
  const canSubmit =
    title.trim().length > 0 &&
    (!isLesson || (categoryId !== "" && videoPath !== null));

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (canSubmit && !save.isPending) {
      save.mutate(
        String(
          new FormData(event.currentTarget).get("description") ?? "",
        ).trim(),
      );
    }
  }

  const files = media.data ?? [];
  const options =
    videoPath && !files.includes(videoPath) ? [...files, videoPath] : files;
  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      onClose={save.isPending ? undefined : onClose}
      aria-labelledby={titleId}
    >
      <form onSubmit={submit}>
        <DialogTitle id={titleId}>{t(dialogTitle)}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2}>
            {save.isError && (
              <Alert severity="error">{apiErrorMessage(save.error, t)}</Alert>
            )}
            <TextField
              label={t("library.title")}
              value={title}
              onChange={(event) => setTitle(event.target.value)}
              autoFocus
              required
              disabled={save.isPending}
              slotProps={{ htmlInput: { maxLength: 120 } }}
            />
            <TextField
              label={t("library.description")}
              name="description"
              defaultValue={existing?.description ?? ""}
              multiline
              minRows={3}
              maxRows={8}
              disabled={save.isPending}
              slotProps={{ htmlInput: { maxLength: 2000 } }}
            />
            {!isLesson && (
              <CourseFields
                userId={userId}
                author={author}
                setAuthor={setAuthor}
                existingCover={editedCourse && courseCoverUrl(editedCourse)}
                cover={cover}
                setCover={setCover}
                busy={save.isPending}
              />
            )}
            {isLesson && categories.data && (
              <TextField
                select
                label={t("library.course")}
                value={categoryId}
                onChange={(event) => setCategoryId(event.target.value)}
                disabled={save.isPending}
              >
                {categories.data.map((category) => (
                  <MenuItem key={category.id} value={category.id}>
                    {category.title}
                  </MenuItem>
                ))}
              </TextField>
            )}
            {isLesson && media.isError && (
              <Alert
                severity="error"
                action={
                  <Button onClick={() => void media.refetch()}>
                    {t("common.retry")}
                  </Button>
                }
              >
                {apiErrorMessage(media.error, t)}
              </Alert>
            )}
            {isLesson && (
              <Autocomplete
                options={options}
                value={videoPath}
                onChange={(_, value) => setVideoPath(value)}
                loading={media.isFetching}
                loadingText={t("common.loading")}
                noOptionsText={t("library.noFiles")}
                disabled={save.isPending}
                dir="ltr"
                renderInput={(params) => (
                  <TextField
                    {...params}
                    label={t("library.videoFile")}
                    helperText={
                      media.isSuccess && files.length === 0
                        ? t("library.noFiles")
                        : undefined
                    }
                    required
                  />
                )}
              />
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={save.isPending}>
            {t("common.cancel")}
          </Button>
          <Button
            type="submit"
            variant="contained"
            disabled={!canSubmit}
            loading={save.isPending}
          >
            {t(existing ? "common.save" : "common.create")}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
