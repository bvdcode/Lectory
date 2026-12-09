import InfoOutlined from "@mui/icons-material/InfoOutlined";
import { Alert, AlertTitle, Button, Stack } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  changeAccount,
  sessionKey,
  type SessionStatus,
} from "../accounts/accountsApi";
import { courseConfirmationKey } from "./courseContentWarning";
import { libraryPath } from "./libraryRoutes";

export default function ContentWarning({
  courseId,
  userId,
  token,
  backTo = libraryPath,
}: {
  courseId: string;
  userId: string;
  token: string;
  backTo?: string;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const key = courseConfirmationKey(courseId);
  const confirmation = useMutation({
    mutationFn: () =>
      changeAccount(`/api/auth/preferences/${key}`, token, "PUT", {
        value: "true",
      }),
    onSuccess: async () => {
      await client.cancelQueries({ queryKey: sessionKey, exact: true });
      client.setQueryData<SessionStatus>(sessionKey, (session) => {
        if (session?.user?.id !== userId) {
          return session;
        }
        return {
          ...session,
          user: {
            ...session.user,
            preferences: { ...session.user.preferences, [key]: "true" },
          },
        };
      });
    },
  });

  return (
    <Stack spacing={1.5}>
      <Alert
        severity="info"
        icon={<InfoOutlined />}
        sx={{ "& .MuiAlert-message": { minWidth: 0 } }}
      >
        <AlertTitle>{t("library.contentWarning.title")}</AlertTitle>
        {t("library.contentWarning.description")}
        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{ flexWrap: "wrap", mt: 1.5 }}
        >
          <Button
            variant="contained"
            onClick={() => confirmation.mutate()}
            loading={confirmation.isPending}
          >
            {t("library.contentWarning.continue")}
          </Button>
          <Button color="inherit" component={Link} to={backTo}>
            {t("common.back")}
          </Button>
        </Stack>
      </Alert>
      {confirmation.isError && (
        <Alert severity="error">{apiErrorMessage(confirmation.error, t)}</Alert>
      )}
    </Stack>
  );
}
