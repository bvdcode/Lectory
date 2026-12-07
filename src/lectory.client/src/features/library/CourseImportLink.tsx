import LinkRounded from "@mui/icons-material/LinkRounded";
import { Alert, Button, Stack } from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { createCourseImportLink } from "./courseTransferApi";
import CourseImportLinkField from "./CourseImportLinkField";

export default function CourseImportLink({
  course,
  token,
  disabled,
}: {
  course: string;
  token: string;
  disabled: boolean;
}) {
  const { t } = useTranslation();
  const link = useMutation({
    mutationFn: () => createCourseImportLink(course, token),
  });

  return (
    <Stack spacing={1}>
      {link.data ? (
        <CourseImportLinkField url={link.data.url} />
      ) : (
        <Button
          type="button"
          size="small"
          startIcon={<LinkRounded />}
          disabled={disabled}
          loading={link.isPending}
          sx={{ alignSelf: "flex-start" }}
          onClick={() => link.mutate()}
        >
          {t("library.transfer.generate")}
        </Button>
      )}
      {link.error && (
        <Alert severity="error">{apiErrorMessage(link.error, t)}</Alert>
      )}
    </Stack>
  );
}
