import LibraryTileCover from "./LibraryTileCover";
import { courseImportStatusLabel } from "./transferMessages";
import CourseMetadata from "./CourseMetadata";
import {
  Box,
  Card,
  CardActionArea,
  CardContent,
  Divider,
  LinearProgress,
  Stack,
  Typography,
} from "@mui/material";
import type { ReactNode } from "react";
import { useTranslation } from "react-i18next";
import type { CourseTransferProgress } from "./courseTransferApi";
import { Link } from "react-router-dom";

export function LibraryTiles({
  columns,
  children,
}: {
  columns: number;
  children: ReactNode;
}) {
  return (
    <Box
      sx={{
        display: "grid",
        gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))`,
        gap: { xs: 2, md: 2.5 },
      }}
    >
      {children}
    </Box>
  );
}

export function LibraryTile({
  to,
  title,
  description,
  detail,
  percent,
  completionMedal = false,
  authorName,
  coverUrl,
  concealCover = false,
  addedAt,
  transfer,
  actions,
}: {
  to: string;
  title: string;
  description: string | null;
  detail?: string;
  percent?: number;
  completionMedal?: boolean;
  authorName?: string | null;
  coverUrl?: string;
  concealCover?: boolean;
  addedAt?: string;
  transfer?: CourseTransferProgress;
  actions?: ReactNode;
}) {
  const { t, i18n } = useTranslation();
  const progressPercent =
    transfer && transfer.totalBytes > 0
      ? Math.min(
          100,
          Math.floor((100 * transfer.copiedBytes) / transfer.totalBytes),
        )
      : 0;
  return (
    <Card
      variant="outlined"
      sx={{
        position: "relative",
        isolation: "isolate",
        "&:hover": { borderColor: "primary.main" },
      }}
    >
      <CardActionArea
        component={Link}
        to={to}
        sx={{
          height: "100%",
          display: "flex",
          flexDirection: "column",
          alignItems: "stretch",
          justifyContent: "flex-start",
        }}
      >
        <LibraryTileCover
          coverUrl={coverUrl}
          concealCover={concealCover}
          importing={Boolean(transfer)}
          hasActions={Boolean(actions)}
          percent={percent}
          completionMedal={completionMedal}
        />
        <CardContent sx={{ width: "100%", minWidth: 0, flex: 1 }}>
          <Typography
            component="h2"
            variant="h6"
            sx={{ overflowWrap: "anywhere" }}
          >
            <bdi>{title}</bdi>
          </Typography>
          {addedAt && (
            <Typography variant="caption" color="text.secondary">
              {addedAt}
            </Typography>
          )}
          {description && (
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.75,
                display: "-webkit-box",
                WebkitBoxOrient: "vertical",
                WebkitLineClamp: 2,
                overflow: "hidden",
                overflowWrap: "anywhere",
              }}
            >
              {description}
            </Typography>
          )}
        </CardContent>
        <Divider />
        <Stack
          direction="row"
          useFlexGap
          spacing={1.5}
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            px: 2,
            py: 1.25,
            color: "text.secondary",
          }}
        >
          {transfer ? (
            <Stack spacing={0.5} sx={{ width: "100%", minWidth: 0 }}>
              <Stack
                direction="row"
                spacing={1}
                sx={{ alignItems: "baseline", justifyContent: "space-between" }}
              >
                <Typography
                  variant="body2"
                  color={transfer.phase === 2 ? "error" : "text.primary"}
                >
                  {t(courseImportStatusLabel[transfer.phase])}
                </Typography>
                {transfer.phase === 0 && (
                  <Typography variant="caption">
                    {new Intl.NumberFormat(i18n.language, {
                      style: "percent",
                    }).format(progressPercent / 100)}
                  </Typography>
                )}
              </Stack>
              {transfer.phase === 0 && (
                <LinearProgress
                  variant="determinate"
                  value={progressPercent}
                  aria-label={t("library.transfer.copying")}
                />
              )}
              {transfer.currentItem && (
                <Typography
                  variant="caption"
                  noWrap
                  title={transfer.currentItem}
                >
                  <bdi>{transfer.currentItem}</bdi>
                </Typography>
              )}
            </Stack>
          ) : (
            <>
              <CourseMetadata
                author={authorName}
                percent={
                  percent !== undefined && percent < 100 ? percent : undefined
                }
                variant="caption"
                noWrap
              />
              <Typography
                variant="caption"
                noWrap
                sx={{ flexShrink: 0, marginInlineStart: "auto" }}
              >
                {detail}
              </Typography>
            </>
          )}
        </Stack>
      </CardActionArea>
      {actions && (
        <Stack
          data-tile-actions
          direction="row-reverse"
          spacing={0.5}
          useFlexGap
          sx={(theme) => ({
            position: "absolute",
            insetBlockStart: 0,
            insetInlineEnd: 0,
            p: 1,
            zIndex: 3,
            "@media (hover: hover) and (pointer: fine)": {
              "&:not(:hover):not(:focus-within) .MuiIconButton-root:not([aria-pressed='true'])":
                { opacity: 0, pointerEvents: "none" },
            },
            "& .MuiIconButton-root": {
              bgcolor: "background.paper",
              boxShadow: 1,
              minWidth: 36,
              minHeight: 36,
              "@media (pointer: coarse)": { minWidth: 44, minHeight: 44 },
              transition: theme.transitions.create("opacity"),
              "&:hover": { bgcolor: "background.default" },
              "&[aria-pressed='true']": {
                color: "primary.contrastText",
                bgcolor: "primary.main",
              },
              "&.Mui-focusVisible": {
                outline: "2px solid",
                outlineColor: "primary.main",
                outlineOffset: 2,
              },
              "@media (prefers-reduced-motion: reduce)": {
                transition: "none",
              },
            },
          })}
        >
          {actions}
        </Stack>
      )}
    </Card>
  );
}
