import { coursePercent, useStudyProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import { Fab, Tooltip } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import usePageTitle from "../../shared/usePageTitle";
import CourseEditor from "./CourseEditor";
import LibrarySurface, { LibraryEmpty, LibraryLoading } from "./LibrarySurface";
import { LibraryTile, LibraryTiles } from "./LibraryTiles";
import { courseCoverUrl, libraryQueryKey, readCourses } from "./libraryApi";
import { coursePath } from "./libraryRoutes";

export default function CoursesPage({ user, session }: AccountPage) {
  const { t } = useTranslation();
  usePageTitle(t("library.heading"));
  const progress = useStudyProgress(user.id);
  const navigate = useNavigate();
  const [adding, setAdding] = useState(false);
  const categories = useQuery({
    queryKey: libraryQueryKey(user.id, "categories"),
    queryFn: ({ signal }) => readCourses(signal),
  });
  if (!categories.data) {
    return (
      <LibraryLoading
        error={categories.error}
        retry={() => void categories.refetch()}
      />
    );
  }

  return (
    <LibrarySurface hasFloatingAction={user.isAdmin}>
      {categories.data.length ? (
        <LibraryTiles>
          {categories.data.map((category) => (
            <LibraryTile
              key={category.id}
              title={category.title}
              authorName={category.authorName}
              coverUrl={courseCoverUrl(category)}
              percent={
                progress.data
                  ? coursePercent(
                      progress.data,
                      category.id,
                      category.lessonCount,
                    )
                  : undefined
              }
              detail={t("library.lessonCount", { count: category.lessonCount })}
              description={category.description}
              to={coursePath(category.id)}
            />
          ))}
        </LibraryTiles>
      ) : (
        <LibraryEmpty>{t("library.emptyCourses")}</LibraryEmpty>
      )}
      {user.isAdmin && (
        <Tooltip title={t("library.addCourse")}>
          <Fab
            color="primary"
            aria-label={t("library.addCourse")}
            onClick={() => setAdding(true)}
            sx={(theme) => ({
              position: "fixed",
              insetInlineEnd: { xs: theme.spacing(2), sm: theme.spacing(3) },
              bottom: `calc(env(safe-area-inset-bottom) + ${theme.spacing(2)})`,
              zIndex: 2,
            })}
          >
            <AddOutlined />
          </Fab>
        </Tooltip>
      )}
      {user.isAdmin && adding && (
        <CourseEditor
          userId={user.id}
          requestToken={session.requestToken}
          onClose={() => setAdding(false)}
          onSaved={(id) => {
            setAdding(false);
            void navigate(coursePath(id));
          }}
        />
      )}
    </LibrarySurface>
  );
}
