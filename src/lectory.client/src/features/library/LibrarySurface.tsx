import ArrowUpwardRounded from "@mui/icons-material/ArrowUpwardRounded";
import VideoLibraryOutlined from "@mui/icons-material/VideoLibraryOutlined";
import {
  Alert,
  Box,
  Button,
  Container,
  Fab,
  Fade,
  Paper,
  Stack,
  Tooltip,
  useMediaQuery,
  Typography,
} from "@mui/material";
import { useRef, useState, type ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { Link, useLocation, useNavigationType } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import PageProgress from "../../shared/PageProgress";
import { pagePadding, pageScrollSurface } from "../../shared/pageLayout";
import { libraryPath } from "./libraryRoutes";

export default function LibrarySurface({
  children,
  showScrollTop = false,
  bottomAction,
}: {
  children: ReactNode;
  showScrollTop?: boolean;
  bottomAction?: ReactNode;
}) {
  const { t } = useTranslation();
  const { pathname } = useLocation();
  const surface = useRef<HTMLDivElement>(null);
  const [scrolled, setScrolled] = useState(false);
  const reducedMotion = useMediaQuery("(prefers-reduced-motion: reduce)");
  const backToTop = t("common.backToTop");
  const showButton = showScrollTop && scrolled;
  const navigation = useNavigationType();
  const movement =
    navigation === "POP"
      ? "library-return"
      : pathname.includes("/lessons/")
        ? "library-lesson"
        : "library-enter";
  return (
    <>
      <Box
        key={pathname}
        ref={surface}
        data-library-scroll-surface
        className={movement}
        tabIndex={showScrollTop ? -1 : undefined}
        onScroll={
          showScrollTop
            ? ({ currentTarget }) =>
                setScrolled(
                  currentTarget.scrollTop >= currentTarget.clientHeight / 2,
                )
            : undefined
        }
        sx={(theme) => ({ ...pageScrollSurface(theme), flex: 1 })}
      >
        <Container
          maxWidth="lg"
          sx={{
            px: pagePadding,
            pt: { xs: 2, sm: 3 },
            pb: bottomAction ? 14 : showScrollTop ? 10 : { xs: 2, sm: 3 },
          }}
        >
          <Stack spacing={{ xs: 2, md: 2.5 }}>{children}</Stack>
        </Container>
      </Box>
      {(showScrollTop || bottomAction) && (
        <Stack
          spacing={1}
          sx={(theme) => ({
            position: "fixed",
            insetInlineEnd: { xs: theme.spacing(2), sm: theme.spacing(3) },
            bottom: `calc(env(safe-area-inset-bottom) + ${theme.spacing(2)})`,
            zIndex: 2,
            pointerEvents: "none",
            "& .MuiFab-root": { pointerEvents: "auto" },
          })}
        >
          <Fade
            in={showButton}
            timeout={reducedMotion ? 0 : undefined}
            mountOnEnter
            unmountOnExit
          >
            <Tooltip title={backToTop} disableInteractive>
              <Fab
                size="small"
                color="primary"
                aria-label={backToTop}
                onClick={() => {
                  surface.current?.focus({ preventScroll: true });
                  surface.current?.scrollTo({
                    top: 0,
                    behavior: reducedMotion ? "instant" : "smooth",
                  });
                }}
              >
                <ArrowUpwardRounded fontSize="small" />
              </Fab>
            </Tooltip>
          </Fade>
          {bottomAction}
        </Stack>
      )}
    </>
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
