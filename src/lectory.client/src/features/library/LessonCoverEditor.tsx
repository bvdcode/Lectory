import AddPhotoAlternateOutlined from "@mui/icons-material/AddPhotoAlternateOutlined";
import { Alert, Box, Button, Stack } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { ApiError } from "../../shared/apiRequest";
import { coverTypes, maximumCoverBytes } from "./courseCoverEdit";
import {
  libraryQueryKey,
  previewUrl,
  writeLessonCover,
  type Lesson,
} from "./libraryApi";

export default function LessonCoverEditor({
  lesson,
  user,
  token,
  disabled,
}: {
  lesson: Lesson;
  user: string;
  token: string;
  disabled: boolean;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const input = useRef<HTMLInputElement>(null);
  const [invalid, setInvalid] = useState(false);
  const write = useMutation({
    mutationFn: (file: File | null) => writeLessonCover(lesson.id, token, file),
    onSuccess: () =>
      client.invalidateQueries({ queryKey: libraryQueryKey(user) }),
  });
  const label = t(
    lesson.coverVersion ? "library.replaceCover" : "library.selectCover",
  );
  const error =
    invalid || (write.error instanceof ApiError && write.error.status === 400)
      ? t("library.invalidCover")
      : write.error
        ? apiErrorMessage(write.error, t)
        : undefined;

  function select(file?: File) {
    if (!file) {
      return;
    }
    write.reset();
    const valid =
      coverTypes.includes(file.type) &&
      file.size > 0 &&
      file.size <= maximumCoverBytes;
    setInvalid(!valid);
    if (valid) {
      write.mutate(file);
    }
  }

  return (
    <Stack spacing={1}>
      <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
        {lesson.coverVersion && (
          <Box
            component="img"
            src={previewUrl(lesson)}
            alt=""
            sx={{
              width: { xs: 64, sm: 96 },
              flexShrink: 0,
              aspectRatio: "16 / 9",
              objectFit: "cover",
              borderRadius: 1,
            }}
          />
        )}
        <Stack
          direction={{ xs: "column", sm: "row" }}
          spacing={0.5}
          useFlexGap
          sx={{
            minWidth: 0,
            alignItems: { xs: "flex-start", sm: "center" },
            flexWrap: "wrap",
          }}
        >
          <Button
            size="small"
            variant="outlined"
            startIcon={<AddPhotoAlternateOutlined />}
            onClick={() => input.current?.click()}
            loading={write.isPending && Boolean(write.variables)}
            disabled={disabled || write.isPending}
          >
            {label}
          </Button>
          {lesson.coverVersion && (
            <Button
              size="small"
              onClick={() => {
                setInvalid(false);
                write.mutate(null);
              }}
              loading={write.isPending && write.variables === null}
              disabled={disabled || write.isPending}
            >
              {t("library.restoreAutoCover")}
            </Button>
          )}
        </Stack>
        <input
          hidden
          type="file"
          ref={input}
          accept={coverTypes.join(",")}
          aria-label={label}
          onChange={(event) => {
            select(event.target.files?.[0]);
            event.target.value = "";
          }}
        />
      </Stack>
      {error && <Alert severity="error">{error}</Alert>}
    </Stack>
  );
}
