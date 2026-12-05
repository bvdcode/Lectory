import {
  Alert,
  Box,
  Button,
  Divider,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
} from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import CourseImportLink from "./CourseImportLink";
import CourseFields from "./CourseFields";
import { courseCoverInput, type CourseCoverEdit } from "./courseCoverEdit";
import {
  courseCoverUrl,
  libraryQueryKey,
  saveItem,
  type Course,
} from "./libraryApi";

export default function CourseEditor({
  course,
  onClose,
  onDelete,
  onSaved,
  userId,
  requestToken,
}: {
  course?: Course;
  onClose: () => void;
  onDelete?: () => void;
  onSaved: (id: string) => void;
  userId: string;
  requestToken: string;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const titleId = useId();
  const [author, setAuthor] = useState(course?.authorName ?? "");
  const [cover, setCover] = useState<CourseCoverEdit>({ kind: "keep" });
  const [title, setTitle] = useState(course?.title ?? "");
  const save = useMutation({
    mutationFn: async (description: string) => {
      return saveItem(
        "categories",
        requestToken,
        {
          title: title.trim(),
          description,
          authorName: author.trim(),
          ...(await courseCoverInput(cover)),
        },
        course?.id,
      );
    },
    onSuccess: async ({ id }) => {
      await queryClient.invalidateQueries({
        queryKey: libraryQueryKey(userId),
      });
      onSaved(id);
    },
  });
  const dialogTitle = course ? "library.editCourse" : "library.addCourse";
  const canSubmit = title.trim().length > 0;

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

  return (
    <Dialog
      open
      fullWidth
      maxWidth="sm"
      onClose={save.isPending ? undefined : onClose}
      aria-labelledby={titleId}
    >
      <Box
        component="form"
        onSubmit={submit}
        sx={{ display: "flex", flexDirection: "column", minHeight: 0 }}
      >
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
              defaultValue={course?.description ?? ""}
              multiline
              minRows={3}
              maxRows={8}
              disabled={save.isPending}
              slotProps={{ htmlInput: { maxLength: 2000 } }}
            />

            <CourseFields
              userId={userId}
              author={author}
              setAuthor={setAuthor}
              existingCover={course && courseCoverUrl(course)}
              cover={cover}
              setCover={setCover}
              busy={save.isPending}
            />
            {course && (
              <CourseImportLink
                course={course.id}
                token={requestToken}
                disabled={save.isPending}
              />
            )}
            {onDelete && (
              <>
                <Divider />
                <Button
                  sx={{ alignSelf: "flex-start" }}
                  size="small"
                  color="error"
                  disabled={save.isPending}
                  onClick={onDelete}
                >
                  {t("library.delete")}
                </Button>
              </>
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
            {t(course ? "common.save" : "common.create")}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  );
}
