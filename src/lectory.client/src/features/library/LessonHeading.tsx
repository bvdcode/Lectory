import ArrowForwardRounded from "@mui/icons-material/ArrowForwardRounded";
import {
  Box,
  Button,
  Link,
  Stack,
  Tooltip,
  useMediaQuery,
} from "@mui/material";
import { useContext } from "react";
import { createPortal } from "react-dom";
import { useTranslation } from "react-i18next";
import { Link as RouterLink } from "react-router-dom";
import { AccountToolbarContext } from "../accounts/accountToolbarContext";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import type { Lesson } from "./libraryApi";
import { coursePath, lessonPath } from "./libraryRoutes";
import LibraryTitle from "./LibraryTitle";
import StudyStatus from "./StudyStatus";

export default function LessonHeading({
  lesson,
  next,
  percent,
  onEdit,
}: {
  lesson: Lesson;
  next?: Lesson;
  percent: number;
  onEdit?: () => void;
}) {
  const { t } = useTranslation();
  const toolbar = useContext(AccountToolbarContext);
  const short = useMediaQuery("(max-height: 44rem)");
  const compact = short && toolbar !== null;
  const edit = onEdit
    ? { label: t("library.editLesson"), onClick: onEdit }
    : undefined;
  const completion = percent > 0 && <StudyStatus percent={percent} compact />;
  const action = next && (
    <Tooltip title={next.title}>
      <Button
        component={RouterLink}
        to={lessonPath(next.id)}
        aria-label={t("library.nextLesson")}
        data-next-lesson
        size="small"
        variant={percent === 100 ? "contained" : "outlined"}
        sx={{
          minWidth: compact ? 36 : { xs: 36, sm: 64 },
          px: compact ? 0.75 : undefined,
          gap: 0.75,
        }}
      >
        {!compact && (
          <Box component="span" sx={{ display: { xs: "none", sm: "inline" } }}>
            {t("library.nextLesson")}
          </Box>
        )}
        <ArrowForwardRounded
          fontSize="small"
          sx={(theme) => ({
            transform: theme.direction === "rtl" ? "scaleX(-1)" : undefined,
          })}
        />
      </Button>
    </Tooltip>
  );

  if (compact) {
    return createPortal(
      <>
        <Stack
          data-lesson-toolbar-title
          sx={(theme) => ({
            position: "absolute",
            insetInline: { xs: theme.spacing(11.5), sm: theme.spacing(17) },
            insetBlock: 0,
            justifyContent: "center",
            gap: 0.25,
            pointerEvents: "auto",
          })}
        >
          <LibraryTitle
            title={lesson.title}
            variant="subtitle1"
            edit={edit}
            centered
          />
          <Stack
            direction="row"
            spacing={0.5}
            sx={{ justifyContent: "center", alignItems: "center" }}
          >
            <Link
              component={RouterLink}
              to={coursePath(lesson.categoryId)}
              title={lesson.categoryTitle}
              variant="caption"
              color="text.secondary"
              underline="hover"
              noWrap
            >
              <bdi>{lesson.categoryTitle}</bdi>
            </Link>
            {completion}
          </Stack>
        </Stack>
        {action && (
          <Box
            sx={(theme) => ({
              position: "absolute",
              insetInlineEnd: theme.spacing(6.25),
              insetBlockStart: "50%",
              transform: "translateY(-50%)",
              pointerEvents: "auto",
            })}
          >
            {action}
          </Box>
        )}
      </>,
      toolbar,
    );
  }

  return (
    <>
      <LibraryBreadcrumbs
        current={lesson.title}
        category={{ id: lesson.categoryId, title: lesson.categoryTitle }}
      />
      <Stack
        direction="row"
        spacing={1}
        sx={{ alignItems: "center", justifyContent: "space-between" }}
      >
        <LibraryTitle title={lesson.title} variant="h4" edit={edit} />
        <Stack
          direction="row"
          spacing={1.5}
          sx={{ alignItems: "center", flexShrink: 0 }}
        >
          {completion}
          {action}
        </Stack>
      </Stack>
    </>
  );
}
