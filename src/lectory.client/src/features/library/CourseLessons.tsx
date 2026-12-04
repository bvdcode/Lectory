import { useQueryClient } from "@tanstack/react-query";
import { libraryQueryKey, type Block } from "./libraryApi";
import { IconButton, Tooltip, Menu, MenuItem } from "@mui/material";
import CourseOutline from "./CourseOutline";
import CourseBlockEditor from "./CourseBlockEditor";
import { groupCourseLessons } from "./courseLessonOrder";
import QuizEditor from "./QuizEditor";
import LessonRows from "./LessonRows";
import type { LessonProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import { Alert, Paper, Stack, Typography } from "@mui/material";
import { useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import LessonEditor from "./LessonEditor";
import LibraryTitle from "./LibraryTitle";
import type { Lesson } from "./libraryApi";
import { lessonPath } from "./libraryRoutes";
import { validVideo, videoAccept } from "./uploadLesson";

export default function CourseLessons({
  courseId,
  blocks,
  lessons,
  progress,
  user,
  session,
}: Pick<AccountPage, "user" | "session"> & {
  courseId: string;
  blocks: Block[];
  lessons: Lesson[];
  progress?: LessonProgress[];
}) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const client = useQueryClient();
  const refresh = () =>
    client.invalidateQueries({ queryKey: libraryQueryKey(user.id) });
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [editBlock, setEditBlock] = useState<Block | "new" | null>(null);
  const [addQuiz, setAddQuiz] = useState(false);
  const input = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File>();
  const [invalid, setInvalid] = useState(false);
  const [over, setOver] = useState(false);
  const { unassigned, sections } = useMemo(
    () => groupCourseLessons(lessons, blocks),
    [lessons, blocks],
  );
  const unassignedId = `course-${courseId}-unassigned`;
  const visibleSections = useMemo(
    () =>
      sections.filter(({ lessons: rows }) => rows.length > 0 || user.isAdmin),
    [sections, user.isAdmin],
  );
  const unassignedTitle = t("library.unassignedLessons");
  const outline = useMemo(
    () => [
      ...(unassigned.length > 0 && visibleSections.length > 0
        ? [{ id: unassignedId, title: unassignedTitle }]
        : []),
      ...visibleSections.map(({ block }) => ({
        id: `course-block-${block.id}`,
        title: block.title,
      })),
    ],
    [unassigned.length, visibleSections, unassignedId, unassignedTitle],
  );

  function choose(next?: File) {
    if (!next) {
      return;
    }
    const valid = validVideo(next);
    setInvalid(!valid);
    if (valid) {
      setFile(next);
    }
  }
  return (
    <Stack
      component="section"
      spacing={2}
      onDragOver={(event) => {
        if (user.isAdmin && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          setOver(!file);
        }
      }}
      onDragLeave={(event) => {
        if (
          !event.currentTarget.contains(
            event.relatedTarget instanceof Node ? event.relatedTarget : null,
          )
        ) {
          setOver(false);
        }
      }}
      onDrop={(event) => {
        if (user.isAdmin && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          setOver(false);
          if (!file) {
            choose(event.dataTransfer.files[0]);
          }
        }
      }}
      sx={
        over
          ? {
              outline: "2px dashed",
              outlineColor: "primary.main",
              outlineOffset: 4,
            }
          : undefined
      }
    >
      {user.isAdmin && (
        <input
          type="file"
          hidden
          ref={input}
          aria-label={t("library.chooseVideo")}
          accept={videoAccept}
          onChange={(event) => {
            choose(event.target.files?.[0]);
            event.target.value = "";
          }}
        />
      )}
      {invalid && <Alert severity="error">{t("library.invalidVideo")}</Alert>}
      {file && (
        <LessonEditor
          courseId={courseId}
          userId={user.id}
          token={session.requestToken}
          initialFile={file}
          onClose={() => setFile(undefined)}
          onSaved={(id) => {
            setFile(undefined);
            void navigate(lessonPath(id));
          }}
        />
      )}
      {lessons.length === 0 && !file && (
        <Paper variant="outlined" sx={{ p: 2, borderStyle: "dashed" }}>
          <Typography color="text.secondary">
            {t(user.isAdmin ? "library.dropVideo" : "library.emptyLessons")}
          </Typography>
        </Paper>
      )}
      {outline.length > 1 && <CourseOutline entries={outline} />}
      {unassigned.length > 0 && (
        <Stack id={unassignedId} sx={{ scrollMarginBlockStart: "3.5rem" }}>
          <LessonRows lessons={unassigned} progress={progress} />
        </Stack>
      )}
      {visibleSections.map(({ block, lessons: rows }) => (
        <Stack
          spacing={1}
          key={block.id}
          id={`course-block-${block.id}`}
          sx={{ scrollMarginBlockStart: "3.5rem" }}
        >
          <LibraryTitle
            component="h2"
            variant="subtitle1"
            title={block.title}
            edit={
              user.isAdmin
                ? {
                    label: t("quiz.editBlock"),
                    onClick: () => setEditBlock(block),
                  }
                : undefined
            }
          />
          {rows.length > 0 && <LessonRows lessons={rows} progress={progress} />}
        </Stack>
      ))}
      <Stack
        direction="row"
        sx={{ alignItems: "center", justifyContent: "space-between", gap: 1 }}
      >
        <Typography variant="caption" color="text.secondary">
          {lessons.length > 0 &&
            t("library.lessonCount", { count: lessons.length })}
        </Typography>
        {user.isAdmin && !file && (
          <Tooltip title={t("library.addLesson")}>
            <IconButton
              aria-label={t("library.addLesson")}
              aria-haspopup="menu"
              aria-expanded={!!anchor}
              onClick={(e) => setAnchor(e.currentTarget)}
            >
              <AddOutlined />
            </IconButton>
          </Tooltip>
        )}
      </Stack>
      <Menu anchorEl={anchor} open={!!anchor} onClose={() => setAnchor(null)}>
        <MenuItem
          onClick={() => {
            setAnchor(null);
            input.current?.click();
          }}
        >
          {t("quiz.video")}
        </MenuItem>
        <MenuItem
          onClick={() => {
            setAnchor(null);
            setAddQuiz(true);
          }}
        >
          {t("quiz.title")}
        </MenuItem>
        <MenuItem
          onClick={() => {
            setAnchor(null);
            setEditBlock("new");
          }}
        >
          {t("quiz.addBlock")}
        </MenuItem>
      </Menu>
      {editBlock && (
        <CourseBlockEditor
          course={courseId}
          block={editBlock === "new" ? undefined : editBlock}
          lessons={lessons}
          position={Math.min(
            10000,
            Math.max(0, ...blocks.map((b) => b.position)) + 1,
          )}
          token={session.requestToken}
          close={() => setEditBlock(null)}
          refresh={refresh}
        />
      )}
      {addQuiz && (
        <QuizEditor
          course={courseId}
          token={session.requestToken}
          close={() => setAddQuiz(false)}
          saved={(id) => {
            void refresh();
            setAddQuiz(false);
            void navigate(lessonPath(id));
          }}
        />
      )}
    </Stack>
  );
}
