import PlayCircleOutlined from "@mui/icons-material/PlayCircleOutlined";
import QuizOutlined from "@mui/icons-material/QuizOutlined";
import ArticleOutlined from "@mui/icons-material/ArticleOutlined";
import GraphicEqRounded from "@mui/icons-material/GraphicEqRounded";
import VisibilityOffOutlined from "@mui/icons-material/VisibilityOffOutlined";
import {
  Box,
  Divider,
  LinearProgress,
  List,
  ListItemButton,
  ListItemText,
  Paper,
} from "@mui/material";
import { useState } from "react";
import { Link } from "react-router-dom";
import type { Lesson } from "./libraryApi";
import { previewUrl } from "./libraryApi";
import { lessonPath } from "./libraryRoutes";
import { LibraryDescriptionExcerpt } from "./LibraryDescription";
import AttachmentIndicator from "./AttachmentIndicator";
import StudyStatus from "./StudyStatus";
import { countedProgress, type LessonProgress } from "./studyApi";
import { concealedImageStyle } from "./courseContentWarning";

function Thumbnail({
  lesson,
  concealed,
}: {
  lesson: Lesson;
  concealed: boolean;
}) {
  const [failed, setFailed] = useState(false);
  return (
    <Box
      sx={{
        position: "relative",
        width: { xs: 68, sm: 104 },
        aspectRatio: "16/9",
        borderRadius: 1,
        overflow: "hidden",
        display: "grid",
        placeItems: "center",
        bgcolor: "brand.main",
        color: "primary.main",
        flexShrink: 0,
      }}
    >
      {concealed && (lesson.quizVersion || lesson.isText || failed) ? (
        <VisibilityOffOutlined fontSize="small" />
      ) : lesson.quizVersion ? (
        <QuizOutlined />
      ) : lesson.isText ? (
        <ArticleOutlined />
      ) : failed ? (
        lesson.isAudio ? (
          <GraphicEqRounded />
        ) : (
          <PlayCircleOutlined />
        )
      ) : (
        <Box
          component="img"
          alt=""
          loading="lazy"
          src={previewUrl(lesson)}
          onError={() => setFailed(true)}
          sx={{
            width: "100%",
            height: "100%",
            objectFit:
              lesson.isAudio && !lesson.coverVersion ? "contain" : "cover",
            ...(concealed && concealedImageStyle),
          }}
        />
      )}
      {lesson.attachmentCount > 0 && (
        <AttachmentIndicator count={lesson.attachmentCount} />
      )}
    </Box>
  );
}
export default function LessonRows({
  lessons,
  progress,
  contentConfirmed = false,
}: {
  lessons: Lesson[];
  progress?: LessonProgress[];
  contentConfirmed?: boolean;
}) {
  return (
    <Paper variant="outlined" sx={{ overflow: "hidden" }}>
      <List disablePadding>
        {lessons.map((lesson, i) => {
          const percent = countedProgress(
            progress?.find((entry) => entry.lessonId === lesson.id)?.percent ??
              0,
          );
          return (
            <Box component="li" key={lesson.id}>
              {i > 0 && <Divider />}
              <ListItemButton
                component={Link}
                to={lessonPath(lesson.id)}
                sx={{
                  gap: { xs: 1, sm: 2 },
                  px: { xs: 1, sm: 1.5 },
                  py: 1,
                  position: "relative",
                  isolation: "isolate",
                }}
              >
                {percent > 0 && (
                  <LinearProgress
                    aria-hidden="true"
                    variant="determinate"
                    value={percent}
                    sx={(theme) => ({
                      position: "absolute",
                      inset: 0,
                      height: "auto",
                      zIndex: -1,
                      bgcolor: "transparent",
                      "& .MuiLinearProgress-bar": {
                        bgcolor: theme.alpha(
                          (theme.vars ?? theme).palette.success.main,
                          0.12,
                        ),
                      },
                    })}
                  />
                )}
                <Thumbnail
                  key={previewUrl(lesson)}
                  lesson={lesson}
                  concealed={lesson.hasSensitiveContent && !contentConfirmed}
                />
                <ListItemText
                  primary={<bdi>{lesson.title}</bdi>}
                  secondary={
                    lesson.description &&
                    (!lesson.isText ||
                      !lesson.hasSensitiveContent ||
                      contentConfirmed) && (
                      <LibraryDescriptionExcerpt text={lesson.description} />
                    )
                  }
                  sx={{ minWidth: 0, overflowWrap: "anywhere" }}
                  slotProps={{ secondary: { noWrap: true } }}
                />
                {percent > 0 && <StudyStatus compact percent={percent} />}
              </ListItemButton>
            </Box>
          );
        })}
      </List>
    </Paper>
  );
}
