import { Button, Stack } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function QuizPackageActions({
  base,
  busy,
  onImport,
}: {
  base: string;
  busy: boolean;
  onImport: (file: File) => void;
}) {
  const { t } = useTranslation();
  return (
    <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap" }}>
      <Button component="label" size="small" disabled={busy}>
        {t("quiz.import")}
        <input
          hidden
          type="file"
          accept=".json,.zip"
          onChange={(event) => {
            const file = event.target.files?.[0];
            if (file) {
              onImport(file);
            }
            event.target.value = "";
          }}
        />
      </Button>
      {base && (
        <Button component="a" href={base + "/export"} size="small">
          {t("quiz.export")}
        </Button>
      )}
    </Stack>
  );
}
