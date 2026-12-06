import PlayCircleOutlined from "@mui/icons-material/PlayCircleOutlined";
import QuizOutlined from "@mui/icons-material/QuizOutlined";
import {
  Box,
  Divider,
  LinearProgress,
  List,
  ListItemButton,
  ListItemText,
  Paper,
  Stack,
} from "@mui/material";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import type { Lesson } from "./libraryApi";
import { previewUrl } from "./libraryApi";
import { lessonPath } from "./libraryRoutes";
import { LibraryDescriptionExcerpt } from "./LibraryDescription";
import AttachmentIndicator from "./AttachmentIndicator";
import StudyStatus from "./StudyStatus";
import type { LessonProgress } from "./studyApi";
function Thumbnail({ lesson }: { lesson: Lesson }) {
  const [failed, setFailed] = useState(false);
  return (
    <Box
      sx={{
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
      {lesson.quizVersion ? (
        <QuizOutlined />
      ) : failed ? (
        <PlayCircleOutlined />
      ) : (
        <Box
          component="img"
          alt=""
          loading="lazy"
          src={previewUrl(lesson)}
          onError={() => setFailed(true)}
          sx={{ width: "100%", height: "100%", objectFit: "cover" }}
        />
      )}
    </Box>
  );
}
export default function LessonRows({
  lessons,
  progress,
}: {
  lessons: Lesson[];
  progress?: LessonProgress[];
}) {
  const { t } = useTranslation();
  return (
    <Paper variant="outlined" sx={{ overflow: "hidden" }}>
      <List disablePadding>
        {lessons.map((lesson, i) => {
          const percent =
            progress?.find((entry) => entry.lessonId === lesson.id)?.percent ??
            0;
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
                <Thumbnail key={previewUrl(lesson)} lesson={lesson} />
                <ListItemText
                  primary={
                    <Stack
                      component="span"
                      direction="row"
                      spacing={0.5}
                      sx={{ alignItems: "baseline" }}
                    >
                      {lesson.attachmentCount > 0 && (
                        <AttachmentIndicator
                          label={t("library.attachmentTotal", {
                            count: lesson.attachmentCount,
                          })}
                        />
                      )}
                      <bdi>{lesson.title}</bdi>
                    </Stack>
                  }
                  secondary={
                    lesson.description && (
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
