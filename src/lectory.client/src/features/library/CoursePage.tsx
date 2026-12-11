import { useCourseAddedAt } from "./useCourseAddedAt";
import CourseMetadata from "./CourseMetadata";
import CourseTags from "./CourseTags";
import { useStudyProgress, coursePercent } from "./studyApi";
import { Box, Divider, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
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
import CourseCover from "./CourseCover";
import ContentWarning from "./ContentWarning";
import { hasCourseConfirmation } from "./courseContentWarning";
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
  const locked =
    category.hasSensitiveContent && !hasCourseConfirmation(user, id);
  const cover = courseCoverUrl(category);
  const percent = coursePercent(progress.data, category.id, lessons.length);
  const credentials = { userId: user.id, requestToken: session.requestToken };
  const close = () => setDialog(null);
  const showOutline = !locked && groups.outline.length > 1;
  const description = category.description && (
    <LibraryDescription text={category.description} hideImages={locked} />
  );
  const courseLessons = (
    <CourseLessons
      key={String(editable && !locked)}
      courseId={id}
      lessons={lessons}
      blocks={shelf.data.blocks}
      groups={groups}
      progress={progress.data}
      user={user}
      session={session}
      editable={editable && !locked}
    />
  );
  return (
    <LibrarySurface fill={locked} showScrollTop={!locked}>
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: "minmax(0, 1fr)",
          flex: locked ? 1 : undefined,
        }}
      >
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
            <Box
              sx={{
                display: "grid",
                gridTemplateColumns: cover
                  ? "auto minmax(0, 1fr)"
                  : "minmax(0, 1fr)",
                gridTemplateAreas: cover
                  ? {
                      xs: '"cover heading" "metadata metadata"',
                      sm: '"cover heading" "cover metadata"',
                    }
                  : '"heading" "metadata"',
                alignItems: "start",
                columnGap: { xs: 1.5, sm: 2.5 },
                rowGap: 0.75,
              }}
            >
              {cover && (
                <Box sx={{ gridArea: "cover" }}>
                  <CourseCover url={cover} concealed={locked} />
                </Box>
              )}
              <Stack
                direction="row"
                spacing={0.5}
                sx={{
                  gridArea: "heading",
                  minWidth: 0,
                  alignItems: "flex-start",
                }}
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
              <Box sx={{ gridArea: "metadata" }}>
                <CourseMetadata
                  author={category.authorName}
                  percent={progress.data ? percent : undefined}
                  lessonCount={lessons.length}
                />
              </Box>
            </Box>
            <CourseTags category={category.category} tags={category.tags} />
            {description}
          </Stack>
          {locked ? (
            <ContentWarning
              courseId={id}
              userId={user.id}
              token={session.requestToken}
              action={t("library.contentWarning.openCourse")}
            >
              {courseLessons}
            </ContentWarning>
          ) : (
            <>
              <Divider />
              {courseLessons}
            </>
          )}
          {editable && dialog === "edit" && (
            <CourseEditor
              {...credentials}
              course={category}
              concealExistingCover={locked}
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
