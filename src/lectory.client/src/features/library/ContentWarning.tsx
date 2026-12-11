import VisibilityOffOutlined from "@mui/icons-material/VisibilityOffOutlined";
import { Alert, Box, Button, Paper, Stack, Typography } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useId, type ReactNode } from "react";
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
  action,
  onContinue,
  player = false,
  children,
}: {
  courseId: string;
  userId: string;
  token: string;
  backTo?: string;
  action: string;
  onContinue?: () => void;
  player?: boolean;
  children: ReactNode;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const titleId = useId();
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
    <Box
      data-content-warning
      sx={{
        position: "relative",
        isolation: "isolate",
        display: "grid",
        placeItems: "center",
        flex: player ? undefined : 1,
        aspectRatio: player ? { sm: "16 / 9" } : undefined,
        minHeight: "min-content",
        overflow: "hidden",
        borderRadius: player ? 1.5 : 2,
        bgcolor: {
          xs: "background.paper",
          sm: player ? "brand.video" : "action.hover",
        },
        p: { xs: 1.5, sm: 3 },
      }}
    >
      <Box
        aria-hidden="true"
        inert
        sx={{
          position: "absolute",
          inset: 0,
          zIndex: -1,
          filter: "blur(0.75rem)",
          opacity: { xs: 0.25, sm: 0.45 },
        }}
      >
        {children}
      </Box>
      <Paper
        component="section"
        aria-labelledby={titleId}
        variant="outlined"
        sx={{
          width: "100%",
          maxWidth: 420,
          bgcolor: { xs: "transparent", sm: "background.paper" },
          borderWidth: { xs: 0, sm: 1 },
          p: { xs: 2, sm: 3 },
          textAlign: "center",
        }}
      >
        <Stack spacing={{ xs: 1, sm: 1.5 }} sx={{ alignItems: "center" }}>
          <VisibilityOffOutlined color="primary" fontSize="large" />
          <Typography
            component="h2"
            variant="h6"
            id={titleId}
            sx={{ lineHeight: 1.25 }}
          >
            {t("library.contentWarning.title")}
          </Typography>
          <Typography
            variant="body2"
            sx={{ color: { xs: "text.primary", sm: "text.secondary" } }}
          >
            {t("library.contentWarning.description")}
          </Typography>
          {confirmation.isError && (
            <Alert severity="error">
              {apiErrorMessage(confirmation.error, t)}
            </Alert>
          )}
          <Stack
            direction="row"
            spacing={1}
            useFlexGap
            sx={{ flexWrap: "wrap", justifyContent: "center" }}
          >
            <Button component={Link} to={backTo} color="inherit">
              {t("common.back")}
            </Button>
            <Button
              variant="contained"
              onClick={onContinue ?? (() => confirmation.mutate())}
              disabled={onContinue !== undefined && confirmation.isPending}
              loading={onContinue === undefined && confirmation.isPending}
            >
              {action}
            </Button>
          </Stack>
          {onContinue ? (
            <Button
              size="small"
              onClick={() => confirmation.mutate()}
              loading={confirmation.isPending}
              sx={{ color: { xs: "text.primary", sm: "primary.main" } }}
            >
              {t("library.contentWarning.remember")}
            </Button>
          ) : (
            <Typography
              variant="caption"
              sx={{ color: { xs: "text.primary", sm: "text.secondary" } }}
            >
              {t("library.contentWarning.remembered")}
            </Typography>
          )}
        </Stack>
      </Paper>
    </Box>
  );
}
