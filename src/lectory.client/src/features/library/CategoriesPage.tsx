import AddOutlined from "@mui/icons-material/AddOutlined";
import { Button } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import LibraryItemEditor from "./LibraryItemEditor";
import LibrarySurface, {
  LibraryEmpty,
  LibraryHeading,
  LibraryLoading,
} from "./LibrarySurface";
import { LibrarySearch, LibraryTile, LibraryTiles } from "./LibraryTiles";
import { libraryQueryKey, matchesSearch, readCategories } from "./libraryApi";
import { categoryPath } from "./libraryRoutes";

export default function CategoriesPage({ user, session }: AccountPage) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
  const [adding, setAdding] = useState(false);
  const categories = useQuery({
    queryKey: libraryQueryKey(user.id, "categories"),
    queryFn: ({ signal }) => readCategories(signal),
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
        title={t("library.heading")}
        actions={
          <>
            {categories.data.length > 0 && (
              <LibrarySearch
                label={t("library.searchCategories")}
                value={query}
                onChange={setQuery}
              />
            )}
            {user.isAdmin && (
              <Button
                variant="contained"
                startIcon={<AddOutlined />}
                onClick={() => setAdding(true)}
              >
                {t("library.addCategory")}
              </Button>
            )}
          </>
        }
      />
      {visible.length ? (
        <LibraryTiles>
          {visible.map((category) => (
            <LibraryTile
              key={category.id}
              kind="category"
              title={category.title}
              detail={t("library.lessonCount", { count: category.lessonCount })}
              description={category.description}
              to={categoryPath(category.id)}
            />
          ))}
        </LibraryTiles>
      ) : (
        <LibraryEmpty>
          {t(filter ? "library.noResults" : "library.emptyCategories")}
        </LibraryEmpty>
      )}
      {adding && (
        <LibraryItemEditor
          item={{ kind: "category" }}
          userId={user.id}
          requestToken={session.requestToken}
          onClose={() => setAdding(false)}
          onSaved={(id) => {
            setAdding(false);
            void navigate(categoryPath(id));
          }}
        />
      )}
    </LibrarySurface>
  );
}
