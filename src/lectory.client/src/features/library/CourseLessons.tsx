import { LibraryHeading } from "./LibrarySurface";
import StudyStatus from "./StudyStatus";
import type { LessonProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import FileUploadOutlined from "@mui/icons-material/FileUploadOutlined";
import PlayCircleOutlined from "@mui/icons-material/PlayCircleOutlined";
import {
  Alert,
  Box,
  Button,
  Divider,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import LessonEditor from "./LessonEditor";
import { LibrarySearch } from "./LibraryTiles";
import { matchesSearch, type Lesson } from "./libraryApi";
import { lessonPath } from "./libraryRoutes";
import { validVideo, videoAccept } from "./uploadLesson";

export default function CourseLessons({
  courseId,
  lessons,
  progress,
  user,
  session,
}: Pick<AccountPage, "user" | "session"> & {
  courseId: string;
  lessons: Lesson[];
  progress?: LessonProgress[];
}) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const input = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File>();
  const [invalid, setInvalid] = useState(false);
  const [over, setOver] = useState(false);
  const [query, setQuery] = useState("");
  const filtered = lessons.filter((lesson) =>
    matchesSearch(lesson, query.trim().toLocaleLowerCase()),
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
      <LibraryHeading
        heading={
          <Typography
            component="h2"
            variant="subtitle1"
            sx={{ fontWeight: 700 }}
          >
            {t("study.lessons")}{" "}
            <Typography
              component="span"
              variant="caption"
              color="text.secondary"
            >
              {lessons.length}
            </Typography>
          </Typography>
        }
        search={
          lessons.length > 1 &&
          !file && (
            <LibrarySearch
              label={t("library.searchLessons")}
              value={query}
              onChange={setQuery}
            />
          )
        }
        addLabel={t("library.addLesson")}
        onAdd={
          user.isAdmin && lessons.length > 0 && !file
            ? () => input.current?.click()
            : undefined
        }
      />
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
      {lessons.length === 0 &&
        !file &&
        (user.isAdmin ? (
          <Paper
            variant="outlined"
            sx={{ p: { xs: 2, sm: 3 }, borderStyle: "dashed" }}
          >
            <Stack
              direction={{ xs: "column", sm: "row" }}
              spacing={2}
              sx={{ alignItems: { xs: "flex-start", sm: "center" } }}
            >
              <FileUploadOutlined color="primary" fontSize="large" />
              <Box sx={{ flex: 1 }}>
                <Typography variant="subtitle1">
                  {t("library.emptyLessons")}
                </Typography>
                <Typography color="text.secondary" variant="body2">
                  {t("library.dropVideo")}
                </Typography>
              </Box>
              <Button
                variant="contained"
                startIcon={<AddOutlined />}
                onClick={() => input.current?.click()}
              >
                {t("library.addLesson")}
              </Button>
            </Stack>
          </Paper>
        ) : (
          <Typography color="text.secondary">
            {t("library.emptyLessons")}
          </Typography>
        ))}
      {lessons.length > 0 &&
        (filtered.length ? (
          <Paper variant="outlined">
            <List disablePadding>
              {filtered.map((lesson, index) => (
                <Box component="li" key={lesson.id}>
                  {index > 0 && <Divider />}
                  <ListItemButton component={Link} to={lessonPath(lesson.id)}>
                    <ListItemIcon>
                      <PlayCircleOutlined color="primary" />
                    </ListItemIcon>
                    <ListItemText
                      primary={<bdi>{lesson.title}</bdi>}
                      secondary={
                        lesson.description && <bdi>{lesson.description}</bdi>
                      }
                      sx={{ overflowWrap: "anywhere" }}
                      slotProps={{ secondary: { noWrap: true } }}
                    />
                    {progress && (
                      <StudyStatus
                        percent={
                          progress.find((p) => p.lessonId === lesson.id)
                            ?.percent ?? 0
                        }
                      />
                    )}
                  </ListItemButton>
                </Box>
              ))}
            </List>
          </Paper>
        ) : (
          <Typography color="text.secondary">
            {t("library.noResults")}
          </Typography>
        ))}
    </Stack>
  );
}
