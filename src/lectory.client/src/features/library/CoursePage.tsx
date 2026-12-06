import { useCourseAddedAt } from "./useCourseAddedAt";
import CourseMetadata from "./CourseMetadata";
import { useStudyProgress, coursePercent } from "./studyApi";
import { Box, ButtonBase, Chip, Divider, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router-dom";
import { PhotoProvider, PhotoView } from "react-photo-view";
import "react-photo-view/dist/react-photo-view.css";
import type { AccountPage } from "../accounts/AccountPageLayout";
import usePageTitle from "../../shared/usePageTitle";
import CourseLessons from "./CourseLessons";
import CourseOutline from "./CourseOutline";
import {
  groupCourseLessons,
  unassignedLessonAnchor,
} from "./courseLessonOrder";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LibraryDescription from "./LibraryDescription";
import LibraryTitle from "./LibraryTitle";
import CourseEditor from "./CourseEditor";
import CourseFavoriteButton from "./CourseFavoriteButton";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import { courseCoverUrl, courseShelfKey, readCourse } from "./libraryApi";
import { useLibraryEditMode } from "./libraryEditMode";
import { libraryPath } from "./libraryRoutes";

export default function CoursePage(account: AccountPage) {
  const { id = "" } = useParams();
  return <CourseShelf key={id} {...account} id={id} />;
}

function CourseShelf({ id, user, session }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const { editSession } = useLibraryEditMode();
  const editable = editSession !== null;
  const addedAt = useCourseAddedAt();
  const navigate = useNavigate();
  const progress = useStudyProgress(user.id);
  const [dialog, setDialog] = useState<"edit" | "delete" | null>(null);
  const shelf = useQuery({
    queryKey: courseShelfKey(user.id, id),
    queryFn: ({ signal }) => readCourse(id, signal),
    retry: false,
  });
  usePageTitle(shelf.data?.category.title);
  const unassignedTitle = t("library.unassignedLessons");
  const groups = useMemo(() => {
    if (!shelf.data) {
      return null;
    }
    const { unassigned, sections } = groupCourseLessons(
      shelf.data.lessons,
      shelf.data.blocks,
    );
    const visible = sections
      .filter(({ lessons }) => lessons.length > 0 || editable)
      .map((section) => ({
        ...section,
        anchor: `course-block-${section.block.id}`,
      }));
    const outline = visible.map(({ anchor, block }) => ({
      id: anchor,
      title: block.title,
    }));
    if (unassigned.length > 0 && outline.length > 0) {
      outline.unshift({ id: unassignedLessonAnchor, title: unassignedTitle });
    }
    return { unassigned, sections: visible, outline };
  }, [shelf.data, editable, unassignedTitle]);
  if (!shelf.data || !groups) {
    return (
      <LibraryLoading error={shelf.error} retry={() => void shelf.refetch()} />
    );
  }
  const { category, lessons } = shelf.data;
  const cover = courseCoverUrl(category);
  const percent = coursePercent(progress.data, category.id, lessons.length);
  const credentials = { userId: user.id, requestToken: session.requestToken };
  const close = () => setDialog(null);
  const showOutline = groups.outline.length > 1;
  return (
    <LibrarySurface showScrollTop>
      <Box sx={{ display: "grid", gridTemplateColumns: "minmax(0, 1fr)" }}>
        <Stack
          spacing={{ xs: 2, md: 2.5 }}
          sx={{ gridArea: "1 / 1", minWidth: 0 }}
        >
          <Box
            sx={(theme) => ({
              display: "flex",
              alignItems: "center",
              minHeight: showOutline ? 32 : undefined,
              paddingInlineEnd: showOutline ? theme.spacing(6) : undefined,
              "& > nav": { minWidth: 0 },
            })}
          >
            <LibraryBreadcrumbs current={category.title} />
          </Box>
          <Stack spacing={1.5}>
            <Stack
              direction="row"
              spacing={{ xs: 1.5, sm: 2.5 }}
              sx={{ alignItems: "flex-start" }}
            >
              {cover && (
                <PhotoProvider className="course-cover-gallery">
                  <PhotoView src={cover}>
                    <ButtonBase
                      aria-label={t("library.viewCover")}
                      sx={{
                        width: { xs: 64, sm: 104 },
                        aspectRatio: "4 / 3",
                        flexShrink: 0,
                        borderRadius: 1.5,
                        overflow: "hidden",
                        cursor: "zoom-in",
                        "&.Mui-focusVisible": {
                          outline: "2px solid",
                          outlineColor: "primary.main",
                          outlineOffset: 2,
                        },
                      }}
                    >
                      <Box
                        component="img"
                        alt=""
                        src={cover}
                        sx={{
                          width: "100%",
                          height: "100%",
                          objectFit: "cover",
                        }}
                      />
                    </ButtonBase>
                  </PhotoView>
                </PhotoProvider>
              )}
              <Stack spacing={0.75} sx={{ minWidth: 0, flex: 1 }}>
                <Stack
                  direction="row"
                  spacing={0.5}
                  sx={{ alignItems: "flex-start" }}
                >
                  <CourseFavoriteButton
                    userId={user.id}
                    courseId={category.id}
                    token={session.requestToken}
                  />
                  <LibraryTitle
                    title={category.title}
                    variant="h3"
                    edit={
                      editable
                        ? {
                            label: t("library.editCourse"),
                            onClick: () => setDialog("edit"),
                          }
                        : undefined
                    }
                  />
                </Stack>
                <CourseMetadata
                  author={category.authorName}
                  percent={progress.data ? percent : undefined}
                  lessonCount={lessons.length}
                />
              </Stack>
            </Stack>
            {(category.category || Boolean(category.tags?.length)) && (
              <Stack
                direction="row"
                spacing={0.75}
                useFlexGap
                sx={{ flexWrap: "wrap" }}
              >
                {category.category && (
                  <Chip
                    component={Link}
                    clickable
                    size="small"
                    label={category.category}
                    to={
                      libraryPath +
                      "?" +
                      new URLSearchParams({ category: category.category })
                    }
                    sx={{ maxWidth: "100%" }}
                  />
                )}
                {category.tags?.map((tag) => (
                  <Chip
                    key={tag}
                    component={Link}
                    clickable
                    size="small"
                    variant="outlined"
                    label={tag}
                    to={libraryPath + "?" + new URLSearchParams({ tag })}
                    sx={{ maxWidth: "100%" }}
                  />
                ))}
              </Stack>
            )}
            {category.description && (
              <LibraryDescription text={category.description} />
            )}
          </Stack>
          <Divider />
          <CourseLessons
            key={String(editable)}
            courseId={id}
            lessons={lessons}
            blocks={shelf.data.blocks}
            groups={groups}
            progress={progress.data}
            user={user}
            session={session}
            editable={editable}
          />
          {editable && dialog === "edit" && (
            <CourseEditor
              {...credentials}
              course={category}
              onDelete={() => setDialog("delete")}
              onClose={close}
              onSaved={close}
            />
          )}
          {editable && dialog === "delete" && (
            <DeleteLibraryItemDialog
              {...credentials}
              item={category}
              collection="categories"
              addedAt={addedAt(category.createdAt)}
              lessonCount={lessons.length}
              onClose={close}
              onDeleted={() => void navigate(libraryPath)}
            />
          )}
        </Stack>
        {showOutline && <CourseOutline entries={groups.outline} />}
      </Box>
    </LibrarySurface>
  );
}
