import AddOutlined from "@mui/icons-material/AddOutlined";
import DeleteOutlined from "@mui/icons-material/DeleteOutlined";
import EditOutlined from "@mui/icons-material/EditOutlined";
import { Button } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import LibraryItemEditor from "./LibraryItemEditor";
import LibrarySurface, {
  LibraryEmpty,
  LibraryHeading,
  LibraryLoading,
} from "./LibrarySurface";
import { LibrarySearch, LibraryTile, LibraryTiles } from "./LibraryTiles";
import { libraryQueryKey, matchesSearch, readCourse } from "./libraryApi";
import { lessonPath, libraryPath } from "./libraryRoutes";

export default function CoursePage(account: AccountPage) {
  const { id = "" } = useParams();
  return <CourseShelf key={id} {...account} id={id} />;
}

function CourseShelf({ id, user, session }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
  const [dialog, setDialog] = useState<"add" | "edit" | "delete" | null>(null);
  const shelf = useQuery({
    queryKey: libraryQueryKey(user.id, "category", id),
    queryFn: ({ signal }) => readCourse(id, signal),
    retry: false,
  });

  if (!shelf.data) {
    return (
      <LibraryLoading error={shelf.error} retry={() => void shelf.refetch()} />
    );
  }

  const { category, lessons } = shelf.data;
  const filter = query.trim().toLocaleLowerCase();
  const visible = lessons.filter((lesson) => matchesSearch(lesson, filter));
  const close = () => setDialog(null);
  const credentials = { userId: user.id, requestToken: session.requestToken };
  return (
    <LibrarySurface>
      <LibraryBreadcrumbs current={category.title} />
      <LibraryHeading
        title={category.title}
        byline={category.authorName}
        description={category.description}
        actions={
          user.isAdmin && (
            <>
              <Button
                variant="outlined"
                startIcon={<EditOutlined />}
                onClick={() => setDialog("edit")}
              >
                {t("library.edit")}
              </Button>
              {category.lessonCount === 0 && (
                <Button
                  color="error"
                  startIcon={<DeleteOutlined />}
                  onClick={() => setDialog("delete")}
                >
                  {t("library.delete")}
                </Button>
              )}
              <Button
                variant="contained"
                startIcon={<AddOutlined />}
                onClick={() => setDialog("add")}
              >
                {t("library.addLesson")}
              </Button>
            </>
          )
        }
      />
      {lessons.length > 0 && (
        <LibrarySearch
          label={t("library.searchLessons")}
          value={query}
          onChange={setQuery}
        />
      )}
      {visible.length ? (
        <LibraryTiles>
          {visible.map((lesson) => (
            <LibraryTile
              key={lesson.id}
              kind="lesson"
              title={lesson.title}
              description={lesson.description}
              to={lessonPath(lesson.id)}
            />
          ))}
        </LibraryTiles>
      ) : (
        <LibraryEmpty>
          {t(filter ? "library.noResults" : "library.emptyLessons")}
        </LibraryEmpty>
      )}
      {dialog === "add" && (
        <LibraryItemEditor
          {...credentials}
          item={{ kind: "lesson", categoryId: category.id }}
          onClose={close}
          onSaved={(lessonId) => {
            close();
            void navigate(lessonPath(lessonId));
          }}
        />
      )}
      {dialog === "edit" && (
        <LibraryItemEditor
          {...credentials}
          item={{ kind: "course", category }}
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
