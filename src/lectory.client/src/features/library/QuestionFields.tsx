import AddPhotoAlternateOutlined from "@mui/icons-material/AddPhotoAlternateOutlined";
import CloseOutlined from "@mui/icons-material/CloseOutlined";
import {
  Box,
  Button,
  Checkbox,
  Divider,
  FormControlLabel,
  IconButton,
  Paper,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useTranslation } from "react-i18next";
import type { AuthoredQuestion } from "./quizApi";
import { coverTypes } from "./courseCoverEdit";
function Photo({
  name,
  src,
  change,
  remove,
}: {
  name: string;
  src?: string;
  change: (file: File) => void;
  remove: () => void;
}) {
  const { t } = useTranslation();
  return (
    <Stack
      direction="row"
      spacing={0.5}
      sx={{ alignItems: "center", flexWrap: "wrap" }}
    >
      {src && (
        <Box
          component="img"
          alt={name}
          src={src}
          sx={{ borderRadius: 1, maxWidth: 96, maxHeight: 60 }}
        />
      )}
      <Button
        component="label"
        size="small"
        startIcon={<AddPhotoAlternateOutlined />}
      >
        {name}
        <input
          hidden
          type="file"
          accept={coverTypes.join(",")}
          onChange={(e) => {
            const f = e.target.files?.[0];
            if (f) {
              change(f);
            }
            e.target.value = "";
          }}
        />
      </Button>
      {src && (
        <IconButton
          size="small"
          aria-label={t("quiz.removeImage")}
          onClick={remove}
        >
          <CloseOutlined fontSize="small" />
        </IconButton>
      )}
    </Stack>
  );
}
export default function QuestionFields({
  q,
  i,
  remove,
  source,
  photo,
  update,
}: {
  q: AuthoredQuestion;
  i: number;
  remove?: () => void;
  source: (key?: string | null) => string | undefined;
  photo: (file: File, set: (path: string) => void) => void;
  update: (patch: Partial<AuthoredQuestion>) => void;
}) {
  const { t } = useTranslation();
  return (
    <Paper variant="outlined" sx={{ p: { xs: 1.5, sm: 2 } }}>
      <Stack spacing={1.5}>
        <Stack
          direction="row"
          sx={{ alignItems: "center", justifyContent: "space-between" }}
        >
          <Typography variant="subtitle1">
            {t("quiz.question", { n: i + 1 })}
          </Typography>
          {!!remove && (
            <IconButton aria-label={t("library.delete")} onClick={remove}>
              <CloseOutlined />
            </IconButton>
          )}
        </Stack>
        <TextField
          multiline
          label={t("quiz.prompt")}
          value={q.text}
          slotProps={{ htmlInput: { maxLength: 2000 } }}
          onChange={(e) => update({ text: e.target.value })}
        />
        <Photo
          name={t("quiz.image")}
          src={source(q.image)}
          change={(f) => photo(f, (image) => update({ image }))}
          remove={() => update({ image: null })}
        />
        {q.choices.map((c, j) => {
          const choice = (patch: Partial<typeof c>) =>
            update({
              choices: q.choices.map((v, k) =>
                k === j ? { ...v, ...patch } : v,
              ),
            });
          return (
            <Stack key={j} spacing={0.5}>
              <Divider />
              <Stack
                direction="row"
                spacing={1}
                sx={{ alignItems: "center", pt: 1 }}
              >
                <TextField
                  fullWidth
                  size="small"
                  label={t("quiz.choice", { n: j + 1 })}
                  value={c.text ?? ""}
                  slotProps={{ htmlInput: { maxLength: 1000 } }}
                  onChange={(e) => choice({ text: e.target.value })}
                />
                {q.choices.length > 2 && (
                  <IconButton
                    aria-label={t("library.delete")}
                    onClick={() =>
                      update({
                        choices: q.choices.filter((_, k) => k !== j),
                        correct: q.correct
                          .filter((k) => k !== j)
                          .map((k) => (k > j ? k - 1 : k)),
                      })
                    }
                  >
                    <CloseOutlined />
                  </IconButton>
                )}
              </Stack>
              <Stack
                direction="row"
                useFlexGap
                spacing={1}
                sx={{ flexWrap: "wrap", alignItems: "center" }}
              >
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={q.correct.includes(j)}
                      onChange={(_, checked) =>
                        update({
                          correct: checked
                            ? [...q.correct, j]
                            : q.correct.filter((k) => k !== j),
                        })
                      }
                    />
                  }
                  label={t("quiz.correct")}
                />
                <Photo
                  name={t("quiz.image")}
                  src={source(c.image)}
                  change={(f) => photo(f, (image) => choice({ image }))}
                  remove={() => choice({ image: null })}
                />
              </Stack>
            </Stack>
          );
        })}
        <Button
          sx={{ alignSelf: "start" }}
          disabled={q.choices.length >= 20}
          onClick={() => update({ choices: [...q.choices, { text: "" }] })}
        >
          {t("quiz.addChoice")}
        </Button>
      </Stack>
    </Paper>
  );
}
