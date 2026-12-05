import {
  Alert,
  Box,
  Button,
  Checkbox,
  FormControl,
  FormControlLabel,
  LinearProgress,
  Paper,
  Radio,
  Stack,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useLayoutEffect, useRef, useState } from "react";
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
  const { t, i18n } = useTranslation();
  const client = useQueryClient();
  const [selected, setSelected] = useState<number[][]>([]);
  const [step, setStep] = useState({ index: 0, direction: 0 });
  const questionHeading = useRef<HTMLLegendElement>(null);
  const query = useQuery({
    queryKey: libraryQueryKey(user, base),
    queryFn: ({ signal }) => loadQuiz<Question[]>(base, signal),
  });
  const score = useMutation({
    mutationFn: (answers: number[][]) => grade(base, token, answers),
    onSuccess: (r) => {
      if (r.correct === r.total) {
        updateProgress(client, user, {
          lessonId: id,
          lastStudiedAt: new Date().toISOString(),
          courseId: course,
          percent: 100,
        });
      }
    },
  });
  const { index, direction } = step;
  const questions = query.data ?? [];
  const question = questions[index];
  const currentAnswers = selected[index] ?? [];
  const last = index === questions.length - 1;

  useLayoutEffect(() => {
    if (direction) {
      questionHeading.current?.focus({ preventScroll: true });
      questionHeading.current?.scrollIntoView({ block: "nearest" });
    }
  }, [index, direction]);

  function choose(answer: number, multiple: boolean) {
    score.reset();
    setSelected((prev) => {
      const next = [...prev];
      const before = prev[index] ?? [];
      next[index] = multiple
        ? before.includes(answer)
          ? before.filter((value) => value !== answer)
          : [...before, answer]
        : [answer];
      return next;
    });
  }

  function move(direction: -1 | 1) {
    setStep((current) => ({ index: current.index + direction, direction }));
  }

  if (!question) {
    if (query.error) {
      return <Alert severity="error">{apiErrorMessage(query.error, t)}</Alert>;
    }
    return query.isPending ? (
      <LinearProgress aria-label={t("common.loading")} />
    ) : null;
  }

  const numbers = new Intl.NumberFormat(i18n.language);
  const error = query.error ?? (last ? score.error : null);

  return (
    <Stack
      component={Paper}
      variant="outlined"
      spacing={2}
      sx={{
        alignSelf: "center",
        width: "100%",
        maxWidth: "46rem",
        p: { xs: 2, sm: 3 },
        minWidth: 0,
      }}
    >
      <Stack spacing={0.75}>
        <Typography variant="body2" color="text.secondary">
          {t("quiz.step", {
            n: numbers.format(index + 1),
            total: numbers.format(questions.length),
          })}
        </Typography>
        <LinearProgress
          variant="determinate"
          value={((index + 1) / questions.length) * 100}
          aria-hidden="true"
          sx={{ borderRadius: 1 }}
        />
      </Stack>
      <FormControl
        key={index}
        component="fieldset"
        fullWidth
        disabled={score.isPending}
        sx={(theme) => ({
          minWidth: 0,
          "@media (prefers-reduced-motion: no-preference)": {
            animation: direction
              ? "quiz-question-enter 180ms ease-out"
              : undefined,
            "--quiz-question-offset": `${direction * (theme.direction === "rtl" ? -12 : 12)}px`,
            "@keyframes quiz-question-enter": {
              from: {
                opacity: 0,
                transform: "translateX(var(--quiz-question-offset))",
              },
            },
          },
        })}
      >
        <Typography
          component="legend"
          variant="h6"
          ref={questionHeading}
          tabIndex={-1}
          sx={{
            lineHeight: 1.35,
            overflowWrap: "anywhere",
            scrollMarginBlockStart: 32,
          }}
        >
          {question.text}
        </Typography>
        {question.image && (
          <Box
            component="img"
            src={imageUrl(base, question.image)}
            alt={question.text}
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
        <Stack spacing={1} sx={{ mt: 1.5 }}>
          {question.choices.map((choice, option) => {
            const checked = currentAnswers.includes(option);
            return (
              <FormControlLabel
                key={option}
                sx={{
                  m: 0,
                  border: 1,
                  borderColor: checked ? "primary.main" : "divider",
                  borderRadius: 1,
                  p: 0.5,
                  alignItems: "center",
                }}
                control={
                  question.multiple ? (
                    <Checkbox
                      checked={checked}
                      onChange={() => choose(option, true)}
                    />
                  ) : (
                    <Radio
                      name={`question-${index}`}
                      checked={checked}
                      onChange={() => choose(option, false)}
                    />
                  )
                }
                label={
                  <Stack sx={{ minWidth: 0, overflowWrap: "anywhere" }}>
                    {choice.image && (
                      <Box
                        component="img"
                        src={imageUrl(base, choice.image)}
                        alt={
                          choice.text ? "" : t("quiz.choice", { n: option + 1 })
                        }
                        sx={{
                          display: "block",
                          maxWidth: "100%",
                          maxHeight: 160,
                          objectFit: "contain",
                          alignSelf: "start",
                        }}
                      />
                    )}
                    {choice.text && <Typography>{choice.text}</Typography>}
                  </Stack>
                }
              />
            );
          })}
        </Stack>
      </FormControl>
      {error && <Alert severity="error">{apiErrorMessage(error, t)}</Alert>}
      {last && score.data && (
        <Alert
          severity={
            score.data.correct === score.data.total ? "success" : "info"
          }
        >
          {t("quiz.score", { n: score.data.correct, total: score.data.total })}
        </Alert>
      )}
      <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: "wrap" }}>
        {index > 0 && (
          <Button disabled={score.isPending} onClick={() => move(-1)}>
            {t("common.back")}
          </Button>
        )}
        {last ? (
          <Button
            variant="contained"
            sx={{ marginInlineStart: "auto" }}
            disabled={
              score.isPending ||
              !questions.every(
                (_, questionIndex) => selected[questionIndex]?.length,
              ) ||
              Boolean(score.data)
            }
            onClick={() => score.mutate(selected)}
          >
            {t("quiz.check")}
          </Button>
        ) : (
          <Button
            variant="contained"
            sx={{ marginInlineStart: "auto" }}
            disabled={!currentAnswers.length}
            onClick={() => move(1)}
          >
            {t("quiz.next")}
          </Button>
        )}
      </Stack>
    </Stack>
  );
}
