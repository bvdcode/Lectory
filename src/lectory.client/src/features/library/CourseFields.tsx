import AddPhotoAlternateOutlined from "@mui/icons-material/AddPhotoAlternateOutlined";
import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Stack,
  TextField,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  coverTypes,
  maximumCoverBytes,
  type CourseCoverEdit,
} from "./courseCoverEdit";
import { libraryQueryKey, readAuthorNames } from "./libraryApi";
import { concealedImageStyle } from "./courseContentWarning";

export default function CourseFields({
  userId,
  children,
  author,
  setAuthor,
  existingCover,
  concealExistingCover,
  cover,
  setCover,
  busy,
}: {
  userId: string;
  children: ReactNode;
  author: string;
  setAuthor: (name: string) => void;
  existingCover?: string;
  concealExistingCover?: boolean;
  cover: CourseCoverEdit;
  setCover: (cover: CourseCoverEdit) => void;
  busy: boolean;
}) {
  const { t } = useTranslation();
  const [invalidCover, setInvalidCover] = useState(false);
  const fileInput = useRef<HTMLInputElement>(null);
  const authors = useQuery({
    queryKey: libraryQueryKey(userId, "authors"),
    queryFn: ({ signal }) => readAuthorNames(signal),
    retry: false,
  });
  const preview = coverPreview(cover, existingCover);

  useEffect(() => {
    if (cover.kind === "replace") {
      return () => URL.revokeObjectURL(cover.preview);
    }
  }, [cover]);

  function select(file?: File) {
    if (!file) {
      return;
    }
    if (
      !coverTypes.includes(file.type) ||
      file.size === 0 ||
      file.size > maximumCoverBytes
    ) {
      setInvalidCover(true);
      return;
    }
    setInvalidCover(false);
    setCover({ kind: "replace", file, preview: URL.createObjectURL(file) });
  }

  return (
    <>
      <Autocomplete
        freeSolo
        options={authors.data ?? []}
        inputValue={author}
        onInputChange={(_, value) => setAuthor(value)}
        disabled={busy}
        renderInput={(params) => (
          <TextField
            {...params}
            label={t("library.author")}
            helperText={
              authors.isError ? apiErrorMessage(authors.error, t) : undefined
            }
            slotProps={{
              ...params.slotProps,
              htmlInput: { ...params.slotProps.htmlInput, maxLength: 120 },
            }}
          />
        )}
      />
      {children}
      {invalidCover && (
        <Alert severity="error">{t("library.invalidCover")}</Alert>
      )}
      {preview && (
        <Box sx={{ overflow: "hidden", borderRadius: 1 }}>
          <Box
            component="img"
            src={preview}
            alt=""
            sx={{
              display: "block",
              width: "100%",
              maxHeight: 180,
              objectFit: "contain",
              bgcolor: "background.default",
              ...(concealExistingCover &&
                cover.kind === "keep" &&
                concealedImageStyle),
            }}
          />
        </Box>
      )}
      <Stack direction="row" useFlexGap spacing={1} sx={{ flexWrap: "wrap" }}>
        <Button
          variant="outlined"
          startIcon={<AddPhotoAlternateOutlined />}
          onClick={() => fileInput.current?.click()}
          disabled={busy}
        >
          {t(preview ? "library.replaceCover" : "library.selectCover")}
        </Button>
        {preview && (
          <Button
            onClick={() => {
              setInvalidCover(false);
              setCover({ kind: "remove" });
            }}
            disabled={busy}
          >
            {t("library.removeCover")}
          </Button>
        )}
        <input
          ref={fileInput}
          type="file"
          accept={coverTypes.join(",")}
          onChange={(event) => {
            select(event.currentTarget.files?.[0]);
            event.currentTarget.value = "";
          }}
          hidden
        />
      </Stack>
    </>
  );
}

function coverPreview(cover: CourseCoverEdit, existing?: string) {
  switch (cover.kind) {
    case "keep":
      return existing;
    case "replace":
      return cover.preview;
    case "remove":
      return undefined;
  }
}
