import CourseMetadata from "./CourseMetadata";
import { useStudyProgress, coursePercent } from "./studyApi";
import { Box, Divider, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import CourseLessons from "./CourseLessons";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LibraryDescription from "./LibraryDescription";
import LibraryTitle from "./LibraryTitle";
import CourseEditor from "./CourseEditor";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import { courseCoverUrl, courseShelfKey, readCourse } from "./libraryApi";
import { libraryPath } from "./libraryRoutes";

export default function CoursePage(account: AccountPage) {
  const { id = "" } = useParams();
  return <CourseShelf key={id} {...account} id={id} />;
}

function CourseShelf({ id, user, session }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const progress = useStudyProgress(user.id);
  const [dialog, setDialog] = useState<"edit" | "delete" | null>(null);
  const shelf = useQuery({
    queryKey: courseShelfKey(user.id, id),
    queryFn: ({ signal }) => readCourse(id, signal),
    retry: false,
  });
  if (!shelf.data) {
    return (
      <LibraryLoading error={shelf.error} retry={() => void shelf.refetch()} />
    );
  }
  const { category, lessons } = shelf.data;
  const cover = courseCoverUrl(category);
  const percent = coursePercent(progress.data, category.id, lessons.length);
  const credentials = { userId: user.id, requestToken: session.requestToken };
  const close = () => setDialog(null);
  return (
    <LibrarySurface showScrollTop>
      <LibraryBreadcrumbs current={category.title} />
      <Stack spacing={1.5}>
        <Stack
          direction="row"
          spacing={{ xs: 1.5, sm: 2.5 }}
          sx={{ alignItems: "flex-start" }}
        >
          {cover && (
            <Box
              component="img"
              alt=""
              src={cover}
              sx={{
                width: { xs: 64, sm: 104 },
                aspectRatio: "4 / 3",
                objectFit: "cover",
                borderRadius: 1.5,
                flexShrink: 0,
              }}
            />
          )}
          <Stack spacing={0.75} sx={{ minWidth: 0, flex: 1 }}>
            <LibraryTitle
              title={category.title}
              variant="h3"
              edit={
                user.isAdmin
                  ? {
                      label: t("library.editCourse"),
                      onClick: () => setDialog("edit"),
                    }
                  : undefined
              }
            />
            <CourseMetadata
              author={category.authorName}
              percent={progress.data ? percent : undefined}
            />
          </Stack>
        </Stack>
        {category.description && (
          <LibraryDescription text={category.description} />
        )}
      </Stack>
      <Divider />
      <CourseLessons
        courseId={id}
        lessons={lessons}
        blocks={shelf.data.blocks}
        progress={progress.data}
        user={user}
        session={session}
      />
      {dialog === "edit" && (
        <CourseEditor
          {...credentials}
          course={category}
          onDelete={
            lessons.length === 0 ? () => setDialog("delete") : undefined
          }
          onClose={close}
          onSaved={close}
        />
      )}
      {dialog === "delete" && (
        <DeleteLibraryItemDialog
          {...credentials}
          item={category}
          collection="categories"
          onClose={close}
          onDeleted={() => void navigate(libraryPath)}
        />
      )}
    </LibrarySurface>
  );
}
