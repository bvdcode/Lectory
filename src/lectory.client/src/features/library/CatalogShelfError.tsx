import { Alert, Button } from "@mui/material";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";

export default function CatalogShelfError({
  error,
  retry,
}: {
  error: Error;
  retry: () => void;
}) {
  const { t } = useTranslation();
  return (
    <Alert
      severity="error"
      action={<Button onClick={retry}>{t("common.retry")}</Button>}
    >
      {apiErrorMessage(error, t)}
    </Alert>
  );
}
