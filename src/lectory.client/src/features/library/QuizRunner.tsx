import {
  Alert,
  Box,
  Button,
  Checkbox,
  FormControl,
  FormControlLabel,
  FormLabel,
  Paper,
  Radio,
  Stack,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { grade, imageUrl, loadQuiz, type Question } from "./quizApi";
import { libraryQueryKey } from "./libraryApi";
import { updateProgress } from "./studyApi";
export default function QuizRunner({
  base,
  user,
  id,
  course,
  token,
}: {
  base: string;
  user: string;
  id: string;
  course: string;
  token: string;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const [selected, setSelected] = useState<number[][]>([]);
  const query = useQuery({
    queryKey: libraryQueryKey(user, base),
    queryFn: ({ signal }) => loadQuiz<Question[]>(base, signal),
  });
  const score = useMutation({
    mutationFn: () => grade(base, token, selected),
    onSuccess: (r) => {
      if (r.correct === r.total) {
        updateProgress(client, user, {
          lessonId: id,
          courseId: course,
          percent: 100,
        });
      }
    },
  });
  const questions = query.data ?? [];
  function toggle(q: number, answer: number, multi: boolean) {
    score.reset();
    setSelected((prev) => {
      const next = [...prev];
      const before = prev[q] ?? [];
      next[q] = multi
        ? before.includes(answer)
          ? before.filter((x) => x !== answer)
          : [...before, answer]
        : [answer];
      return next;
    });
  }
  const error = query.error ?? score.error;
  return (
    <Stack spacing={2}>
      {questions.map((q, i) => (
        <Paper key={i} variant="outlined" sx={{ p: 2 }}>
          <FormControl
            component="fieldset"
            fullWidth
            disabled={score.isPending}
          >
            <FormLabel
              component="legend"
              sx={{
                color: "text.primary",
                fontWeight: 700,
                overflowWrap: "anywhere",
              }}
            >
              {i + 1}. {q.text}
            </FormLabel>
            {q.image && (
              <Box
                component="img"
                src={imageUrl(base, q.image)}
                alt={q.text}
                sx={{
                  display: "block",
                  maxWidth: "100%",
                  maxHeight: 320,
                  objectFit: "contain",
                  my: 1,
                  alignSelf: "start",
                }}
              />
            )}
            <Stack spacing={1} sx={{ mt: 1 }}>
              {q.choices.map((c, j) => (
                <FormControlLabel
                  key={j}
                  sx={{
                    m: 0,
                    border: 1,
                    borderColor: selected[i]?.includes(j)
                      ? "primary.main"
                      : "divider",
                    borderRadius: 1,
                    p: 0.5,
                    alignItems: "center",
                  }}
                  control={
                    q.multiple ? (
                      <Checkbox
                        checked={selected[i]?.includes(j) ?? false}
                        onChange={() => toggle(i, j, true)}
                      />
                    ) : (
                      <Radio
                        name={"question-" + i}
                        checked={selected[i]?.includes(j) ?? false}
                        onChange={() => toggle(i, j, false)}
                      />
                    )
                  }
                  label={
                    <Stack sx={{ minWidth: 0, overflowWrap: "anywhere" }}>
                      {c.image && (
                        <Box
                          component="img"
                          src={imageUrl(base, c.image)}
                          alt={c.text || t("quiz.choice", { n: j + 1 })}
                          sx={{
                            display: "block",
                            maxWidth: "100%",
                            maxHeight: 160,
                            objectFit: "contain",
                            alignSelf: "start",
                          }}
                        />
                      )}
                      {c.text && <Typography>{c.text}</Typography>}
                    </Stack>
                  }
                />
              ))}
            </Stack>
          </FormControl>
        </Paper>
      ))}
      {error && <Alert severity="error">{apiErrorMessage(error, t)}</Alert>}
      {score.data && (
        <Alert
          severity={
            score.data.correct === score.data.total ? "success" : "info"
          }
        >
          {t("quiz.score", { n: score.data.correct, total: score.data.total })}
        </Alert>
      )}
      {questions.length > 0 && (
        <Button
          variant="contained"
          sx={{ alignSelf: "start" }}
          disabled={
            score.isPending ||
            !questions.every((_, i) => selected[i]?.length) ||
            !!score.data
          }
          onClick={() => score.mutate()}
        >
          {t("quiz.check")}
        </Button>
      )}
    </Stack>
  );
}
