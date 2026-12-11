import { useQueryClient } from "@tanstack/react-query";
import { libraryQueryKey, type Block } from "./libraryApi";
import { IconButton, Tooltip, Menu, MenuItem } from "@mui/material";
import CourseBlockEditor from "./CourseBlockEditor";
import { unassignedLessonAnchor } from "./courseLessonOrder";
import QuizEditor from "./QuizEditor";
import LessonRows from "./LessonRows";
import type { LessonProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import { Alert, Box, Paper, Stack, Typography } from "@mui/material";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import LessonEditor from "./LessonEditor";
import LibraryTitle from "./LibraryTitle";
import type { Lesson } from "./libraryApi";
import { lessonPath } from "./libraryRoutes";
import { validVideo, videoAccept } from "./uploadLesson";
import { hasCourseConfirmation } from "./courseContentWarning";

export default function CourseLessons({
  courseId,
  blocks,
  lessons,
  groups,
  progress,
  user,
  session,
  editable,
}: Pick<AccountPage, "user" | "session"> & {
  courseId: string;
  blocks: Block[];
  lessons: Lesson[];
  groups: {
    unassigned: Lesson[];
    sections: { block: Block; lessons: Lesson[]; anchor: string }[];
  };
  progress?: LessonProgress[];
  editable: boolean;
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
  const [draft, setDraft] = useState<{ file?: File } | null>(null);
  const [invalid, setInvalid] = useState(false);
  const [over, setOver] = useState(false);
  const { unassigned, sections } = groups;
  const contentConfirmed = hasCourseConfirmation(user, courseId);

  function choose(next?: File) {
    if (!next) {
      return;
    }
    const valid = validVideo(next);
    setInvalid(!valid);
    if (valid) {
      setDraft({ file: next });
    }
  }
  return (
    <Stack
      component="section"
      spacing={2}
      onDragOver={(event) => {
        if (editable && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          setOver(!draft);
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
        if (editable && event.dataTransfer.types.includes("Files")) {
          event.preventDefault();
          setOver(false);
          if (!draft) {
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
      {editable && (
        <input
          type="file"
          hidden
          ref={input}
          aria-label={t("library.chooseLessonMedia")}
          accept={videoAccept}
          onChange={(event) => {
            choose(event.target.files?.[0]);
            event.target.value = "";
          }}
        />
      )}
      {editable && invalid && (
        <Alert severity="error">{t("library.invalidLessonMedia")}</Alert>
      )}
      {editable && draft && (
        <LessonEditor
          courseId={courseId}
          userId={user.id}
          token={session.requestToken}
          initialFile={draft.file}
          onClose={() => setDraft(null)}
          onSaved={(id) => {
            setDraft(null);
            void navigate(lessonPath(id));
          }}
        />
      )}
      {lessons.length === 0 && (!editable || !draft) && (
        <Paper variant="outlined" sx={{ p: 2, borderStyle: "dashed" }}>
          <Typography color="text.secondary">
            {t(editable ? "library.dropLessonMedia" : "library.emptyLessons")}
          </Typography>
        </Paper>
      )}
      {unassigned.length > 0 && (
        <Stack
          id={unassignedLessonAnchor}
          sx={{ scrollMarginBlockStart: "3.5rem" }}
        >
          <LessonRows
            lessons={unassigned}
            progress={progress}
            contentConfirmed={contentConfirmed}
          />
        </Stack>
      )}
      {sections.map(({ block, lessons: rows, anchor }) => (
        <Stack
          spacing={1}
          key={block.id}
          id={anchor}
          sx={{ scrollMarginBlockStart: "3.5rem" }}
        >
          <LibraryTitle
            component="h2"
            variant="subtitle1"
            title={block.title}
            edit={
              editable
                ? {
                    label: t("quiz.editBlock"),
                    onClick: () => setEditBlock(block),
                  }
                : undefined
            }
          />
          {rows.length > 0 && (
            <LessonRows
              lessons={rows}
              progress={progress}
              contentConfirmed={contentConfirmed}
            />
          )}
        </Stack>
      ))}
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: "minmax(0, 1fr) auto minmax(0, 1fr)",
          alignItems: "center",
          gap: 1,
        }}
      >
        {lessons.length > 0 && (
          <Typography
            variant="caption"
            color="text.secondary"
            sx={{ gridColumn: 2, textAlign: "center" }}
          >
            {t("library.lessonCount", { count: lessons.length })}
          </Typography>
        )}
        {editable && !draft && (
          <Tooltip title={t("library.addLesson")}>
            <IconButton
              aria-label={t("library.addLesson")}
              aria-haspopup="menu"
              aria-expanded={!!anchor}
              sx={{ gridColumn: 3, justifySelf: "end" }}
              onClick={(e) => setAnchor(e.currentTarget)}
            >
              <AddOutlined />
            </IconButton>
          </Tooltip>
        )}
      </Box>
      <Menu
        anchorEl={anchor}
        open={editable && Boolean(anchor)}
        onClose={() => setAnchor(null)}
      >
        <MenuItem
          onClick={() => {
            setAnchor(null);
            input.current?.click();
          }}
        >
          {t("library.chooseLessonMedia")}
        </MenuItem>
        <MenuItem
          onClick={() => {
            setAnchor(null);
            setDraft({});
          }}
        >
          {t("library.textLesson")}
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
      {editable && editBlock && (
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
      {editable && addQuiz && (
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
