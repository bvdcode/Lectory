import { coursePercent, useStudyProgress } from "./studyApi";
import { Typography } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import CourseEditor from "./CourseEditor";
import LibrarySurface, {
  LibraryEmpty,
  LibraryHeading,
  LibraryLoading,
} from "./LibrarySurface";
import { LibrarySearch, LibraryTile, LibraryTiles } from "./LibraryTiles";
import {
  courseCoverUrl,
  libraryQueryKey,
  matchesSearch,
  readCourses,
} from "./libraryApi";
import { coursePath } from "./libraryRoutes";

export default function CoursesPage({ user, session }: AccountPage) {
  const { t } = useTranslation();
  const progress = useStudyProgress(user.id);
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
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

  const filter = query.trim().toLocaleLowerCase();
  const visible = categories.data.filter((category) =>
    matchesSearch(category, filter),
  );
  return (
    <LibrarySurface>
      <LibraryHeading
        heading={
          <Typography component="h1" variant="h4" sx={{ fontWeight: 700 }}>
            {t("library.heading")}
          </Typography>
        }
        search={
          categories.data.length > 0 && (
            <LibrarySearch
              label={t("library.searchCourses")}
              value={query}
              onChange={setQuery}
            />
          )
        }
        addLabel={t("library.addCourse")}
        onAdd={user.isAdmin ? () => setAdding(true) : undefined}
      />
      {visible.length ? (
        <LibraryTiles>
          {visible.map((category) => (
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
        <LibraryEmpty>
          {t(filter ? "library.noResults" : "library.emptyCourses")}
        </LibraryEmpty>
      )}
      {adding && (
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
