import { useQueryClient } from "@tanstack/react-query";
import { libraryQueryKey, type Block } from "./libraryApi";
import { IconButton, Tooltip, Menu, MenuItem } from "@mui/material";
import EditOutlined from "@mui/icons-material/EditOutlined";
import CourseBlockEditor from "./CourseBlockEditor";
import { groupCourseLessons } from "./courseLessonOrder";
import QuizEditor from "./QuizEditor";
import LessonRows from "./LessonRows";
import type { LessonProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import { Alert, Paper, Stack, Typography } from "@mui/material";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import LessonEditor from "./LessonEditor";
import { LibrarySearch } from "./LibraryTiles";
import { matchesSearch, type Lesson } from "./libraryApi";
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
  const [query, setQuery] = useState("");
  const filtered = lessons.filter((lesson) =>
    matchesSearch(lesson, query.trim().toLocaleLowerCase()),
  );
  const { unassigned, sections } = groupCourseLessons(filtered, blocks);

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
      {lessons.length > 1 && !file && (
        <LibrarySearch
          label={t("library.searchLessons")}
          value={query}
          onChange={setQuery}
        />
      )}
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
      {unassigned.length > 0 && (
        <LessonRows lessons={unassigned} progress={progress} />
      )}
      {sections.map(({ block, lessons: rows }) => {
        if (!rows.length && (query || !user.isAdmin)) {
          return null;
        }
        return (
          <Stack spacing={1} key={block.id}>
            <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
              <Typography
                component="h2"
                variant="subtitle1"
                sx={{ overflowWrap: "anywhere" }}
              >
                {block.title}
              </Typography>
              {user.isAdmin && (
                <Tooltip title={t("quiz.editBlock")}>
                  <IconButton
                    size="small"
                    aria-label={t("quiz.editBlock")}
                    onClick={() => setEditBlock(block)}
                  >
                    <EditOutlined fontSize="small" />
                  </IconButton>
                </Tooltip>
              )}
            </Stack>
            {rows.length > 0 && (
              <LessonRows lessons={rows} progress={progress} />
            )}
          </Stack>
        );
      })}
      {query && !filtered.length && (
        <Typography color="text.secondary">{t("library.noResults")}</Typography>
      )}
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
