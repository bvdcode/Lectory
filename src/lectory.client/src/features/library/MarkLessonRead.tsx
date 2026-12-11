import CheckRounded from "@mui/icons-material/CheckRounded";
import { Alert, Button, Stack } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { markLessonRead, updateProgress } from "./studyApi";

export default function MarkLessonRead({
  lesson,
  course,
  user,
  token,
}: {
  lesson: string;
  course: string;
  user: string;
  token: string;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const mark = useMutation({
    mutationFn: () => markLessonRead(lesson, token),
    onSuccess: () =>
      updateProgress(client, user, {
        lessonId: lesson,
        courseId: course,
        percent: 100,
        lastStudiedAt: new Date().toISOString(),
      }),
  });
  return (
    <Stack spacing={1} sx={{ alignItems: "flex-start" }}>
      {mark.error && (
        <Alert severity="error">{apiErrorMessage(mark.error, t)}</Alert>
      )}
      <Button
        variant="outlined"
        startIcon={<CheckRounded />}
        loading={mark.isPending}
        onClick={() => mark.mutate()}
      >
        {t("study.markRead")}
      </Button>
    </Stack>
  );
}
