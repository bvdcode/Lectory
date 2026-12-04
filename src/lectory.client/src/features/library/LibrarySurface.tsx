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
import { Link } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import PageProgress from "../../shared/PageProgress";
import { pagePadding, pageScrollSurface } from "../../shared/pageLayout";
import { libraryPath } from "./libraryRoutes";

export default function LibrarySurface({ children }: { children: ReactNode }) {
  return (
    <Box sx={(theme) => ({ ...pageScrollSurface(theme), flex: 1 })}>
      <Container
        maxWidth="xl"
        sx={{ px: pagePadding, py: { xs: 3, sm: 4, lg: 5 } }}
      >
        <Stack spacing={{ xs: 3, md: 4 }}>{children}</Stack>
      </Container>
    </Box>
  );
}

export function LibraryHeading({
  title,
  byline,
  description,
  actions,
}: {
  title: string;
  byline?: string | null;
  description?: string | null;
  actions?: ReactNode;
}) {
  return (
    <Stack
      direction={{ xs: "column", md: "row" }}
      sx={{
        justifyContent: "space-between",
        alignItems: { xs: "stretch", md: "flex-start" },
        gap: 2,
      }}
    >
      <Stack spacing={0.75} sx={{ minWidth: 0 }}>
        <Typography
          component="h1"
          variant="h3"
          sx={{
            fontSize: { xs: "2rem", sm: "2.45rem" },
            overflowWrap: "anywhere",
          }}
        >
          {title}
        </Typography>
        {byline && (
          <Typography variant="subtitle1" sx={{ overflowWrap: "anywhere" }}>
            {byline}
          </Typography>
        )}
        {description && (
          <Typography
            color="text.secondary"
            sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}
          >
            {description}
          </Typography>
        )}
      </Stack>
      {actions && (
        <Stack
          direction="row"
          useFlexGap
          spacing={1}
          sx={{ flexWrap: "wrap", flexShrink: 0, pt: { md: 0.5 } }}
        >
          {actions}
        </Stack>
      )}
    </Stack>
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
