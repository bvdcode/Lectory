import QuestionFields from "./QuestionFields";
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Stack,
  TextField,
} from "@mui/material";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { fetchApi } from "../../shared/apiRequest";
import { newGuid } from "../../shared/newGuid";
import {
  imageUrl,
  importQuiz,
  loadQuiz,
  quizPath,
  type AuthoredQuestion,
  type QuizDocument,
} from "./quizApi";
import { coverTypes, maximumCoverBytes } from "./courseCoverEdit";
import type { Lesson } from "./libraryApi";
type Props = {
  course: string;
  attachments?: ReactNode;
  token: string;
  lesson?: Lesson;
  close: () => void;
  saved: (id: string) => void;
  onDelete?: () => void;
};
const emptyQuestion = (): AuthoredQuestion => ({
  text: "",
  image: null,
  choices: [{ text: "" }, { text: "" }],
  correct: [],
});
export default function QuizEditor(props: Props) {
  const { lesson } = props;
  const { t } = useTranslation();
  const base = lesson?.quizVersion
    ? quizPath(lesson.id, lesson.quizVersion)
    : "";
  const doc = useQuery({
    queryKey: ["quiz-editor", base],
    enabled: !!base,
    queryFn: ({ signal }) => loadQuiz<QuizDocument>(base + "/document", signal),
    gcTime: 0,
  });
  if (base && !doc.data) {
    return (
      <Dialog open onClose={props.close}>
        <DialogTitle>{t("quiz.title")}</DialogTitle>
        <DialogContent>
          {doc.error ? (
            <Alert severity="error">{apiErrorMessage(doc.error, t)}</Alert>
          ) : (
            t("common.loading")
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={props.close}>{t("common.cancel")}</Button>
        </DialogActions>
      </Dialog>
    );
  }
  return <Form {...props} base={base} initial={doc.data} />;
}
function Form({
  course,
  attachments,
  token,
  lesson,
  close,
  saved,
  onDelete,
  base,
  initial,
}: Props & { base: string; initial?: QuizDocument }) {
  const { t } = useTranslation();
  const [doc, setDoc] = useState<QuizDocument>(
    initial ?? { title: "", questions: [emptyQuestion()] },
  );
  const [error, setError] = useState("");
  const [files, setFiles] = useState(
    new Map<string, { url: string; file: File }>(),
  );
  const urls = useRef(new Set<string>());
  useEffect(() => {
    const selected = urls.current;
    return () => {
      for (const asset of selected.values()) {
        URL.revokeObjectURL(asset);
      }
    };
  }, []);
  const source = (key?: string | null) =>
    key ? (files.get(key)?.url ?? imageUrl(base, key)) : undefined;
  function photo(file: File, set: (path: string) => void) {
    if (!coverTypes.includes(file.type) || file.size > maximumCoverBytes) {
      setError(t("library.invalidCover"));
      return;
    }
    const name = newGuid() + "." + file.type.split("/")[1];
    const key = "images/" + name;
    const url = URL.createObjectURL(file);
    urls.current.add(url);
    setFiles((current) =>
      new Map(current).set(key, {
        url,
        file: new File([file], name, { type: file.type }),
      }),
    );
    setError("");
    set(key);
  }
  function update(index: number, patch: Partial<AuthoredQuestion>) {
    setDoc((d) => ({
      ...d,
      questions: d.questions.map((q, i) =>
        i === index ? { ...q, ...patch } : q,
      ),
    }));
  }
  const write = useMutation({
    mutationFn: async (imported?: File) => {
      if (imported) {
        return importQuiz(
          course,
          token,
          imported,
          [],
          lesson?.id,
          lesson?.quizVersion,
        );
      }
      const refs = new Set(
        doc.questions
          .flatMap((q) => [q.image, ...q.choices.map((c) => c.image)])
          .filter((p): p is string => !!p),
      );
      const assets: File[] = [];
      const names = new Map<string, string>();
      for (const key of refs) {
        const name = newGuid();
        const local = files.get(key)?.file;
        const blob =
          local ?? (await (await fetchApi(imageUrl(base, key))).blob());
        const fileName = name + "." + blob.type.split("/")[1];
        names.set(key, "images/" + fileName);
        assets.push(new File([blob], fileName, { type: blob.type }));
      }
      const normalize = (image?: string | null) =>
        image ? names.get(image) : undefined;
      const manifest: QuizDocument = {
        title: doc.title.trim(),
        questions: doc.questions.map((q) => ({
          ...q,
          text: q.text.trim(),
          image: normalize(q.image),
          choices: q.choices.map((c) => ({
            text: c.text?.trim(),
            image: normalize(c.image),
          })),
        })),
      };
      return importQuiz(
        course,
        token,
        new File([JSON.stringify(manifest)], "quiz.json", {
          type: "application/json",
        }),
        assets,
        lesson?.id,
        lesson?.quizVersion,
      );
    },
    onSuccess: (r) => saved(r.id),
  });
  const valid =
    doc.title.trim() &&
    doc.questions.length &&
    doc.questions.every(
      (q) =>
        q.text.trim() &&
        q.correct.length &&
        q.choices.every((c) => c.text?.trim() || c.image),
    );
  return (
    <Dialog
      open
      fullWidth
      maxWidth="md"
      onClose={write.isPending ? undefined : close}
    >
      <DialogTitle>{t("quiz.title")}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap" }}>
            <Button component="label" size="small" disabled={write.isPending}>
              {t("quiz.import")}
              <input
                hidden
                type="file"
                accept=".json,.zip"
                onChange={(e) => {
                  const f = e.target.files?.[0];
                  if (f) {
                    write.mutate(f);
                  }
                  e.target.value = "";
                }}
              />
            </Button>
            {base && (
              <Button component="a" href={base + "/export"} size="small">
                {t("quiz.export")}
              </Button>
            )}
          </Stack>
          <TextField
            label={t("library.title")}
            value={doc.title}
            slotProps={{ htmlInput: { maxLength: 120 } }}
            onChange={(e) => setDoc({ ...doc, title: e.target.value })}
          />
          {attachments}
          {doc.questions.map((q, i) => (
            <QuestionFields
              key={i}
              q={q}
              i={i}
              source={source}
              photo={photo}
              update={(patch) => update(i, patch)}
              remove={
                doc.questions.length > 1
                  ? () =>
                      setDoc({
                        ...doc,
                        questions: doc.questions.filter((_, k) => k !== i),
                      })
                  : undefined
              }
            />
          ))}
          <Button
            sx={{ alignSelf: "start" }}
            disabled={doc.questions.length >= 100}
            onClick={() =>
              setDoc({ ...doc, questions: [...doc.questions, emptyQuestion()] })
            }
          >
            {t("quiz.addQuestion")}
          </Button>
          {onDelete && (
            <>
              <Divider />
              <Button
                color="error"
                sx={{ alignSelf: "start" }}
                disabled={write.isPending}
                onClick={onDelete}
              >
                {t("library.delete")}
              </Button>
            </>
          )}
          {(error || write.error) && (
            <Alert severity="error">{error || t("quiz.invalid")}</Alert>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={close} disabled={write.isPending}>
          {t("common.cancel")}
        </Button>
        <Button
          variant="contained"
          onClick={() => write.mutate(undefined)}
          disabled={!valid || write.isPending}
        >
          {t("common.save")}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
