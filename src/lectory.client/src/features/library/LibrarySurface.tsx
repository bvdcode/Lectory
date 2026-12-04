import VideoLibraryOutlined from "@mui/icons-material/VideoLibraryOutlined";
import {
  Alert,
  Box,
  Button,
  Container,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import type { ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { Link, useLocation, useNavigationType } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import PageProgress from "../../shared/PageProgress";
import { pagePadding, pageScrollSurface } from "../../shared/pageLayout";
import { libraryPath } from "./libraryRoutes";

export default function LibrarySurface({
  children,
  hasFloatingAction = false,
}: {
  children: ReactNode;
  hasFloatingAction?: boolean;
}) {
  const { pathname } = useLocation();
  const navigation = useNavigationType();
  const movement =
    navigation === "POP"
      ? "library-return"
      : pathname.includes("/lessons/")
        ? "library-lesson"
        : "library-enter";
  return (
    <Box
      key={pathname}
      className={movement}
      sx={(theme) => ({ ...pageScrollSurface(theme), flex: 1 })}
    >
      <Container
        maxWidth="lg"
        sx={{
          px: pagePadding,
          py: { xs: 2, sm: 3 },
          pb: hasFloatingAction ? 10 : undefined,
        }}
      >
        <Stack spacing={{ xs: 2, md: 2.5 }}>{children}</Stack>
      </Container>
    </Box>
  );
}

export function LibraryLoading({
  error,
  retry,
}: {
  error?: Error | null;
  retry: () => void;
}) {
  const { t } = useTranslation();
  if (!error) {
    return <PageProgress />;
  }

  return (
    <LibrarySurface>
      <Button
        component={Link}
        to={libraryPath}
        sx={{ alignSelf: "flex-start" }}
      >
        {t("library.heading")}
      </Button>
      <Alert
        severity="error"
        action={
          <Button color="inherit" onClick={retry}>
            {t("common.retry")}
          </Button>
        }
      >
        {apiErrorMessage(error, t)}
      </Alert>
    </LibrarySurface>
  );
}

export function LibraryEmpty({ children }: { children: ReactNode }) {
  return (
    <Paper variant="outlined" sx={{ p: { xs: 4, sm: 7 }, textAlign: "center" }}>
      <VideoLibraryOutlined color="primary" sx={{ fontSize: 36, mb: 1 }} />
      <Typography color="text.secondary">{children}</Typography>
    </Paper>
  );
}
