import { coursePercent, useStudyProgress } from "./studyApi";
import AddOutlined from "@mui/icons-material/AddOutlined";
import { Fab, Menu, MenuItem, Tooltip } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useSearchParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import usePageTitle from "../../shared/usePageTitle";
import {
  importCardsKey,
  readImportCards,
  type ImportCard,
} from "./courseTransferApi";
import { useCourseAddedAt } from "./useCourseAddedAt";
import CourseImportDialog from "./CourseImportDialog";
import CourseEditor from "./CourseEditor";
import LibrarySurface, { LibraryEmpty, LibraryLoading } from "./LibrarySurface";
import { LibraryTile, LibraryTiles } from "./LibraryTiles";
import { courseCoverUrl, libraryQueryKey, readCourses } from "./libraryApi";
import { coursePath } from "./libraryRoutes";

export default function CoursesPage({ user, session }: AccountPage) {
  const { t, i18n } = useTranslation();
  const cache = useQueryClient();
  const addedAt = useCourseAddedAt();
  usePageTitle(t("library.heading"));
  const progress = useStudyProgress(user.id);
  const navigate = useNavigate();
  const [adding, setAdding] = useState(false);
  const [importing, setImporting] = useState(false);
  const [menu, setMenu] = useState<HTMLElement | null>(null);
  const [params, setParams] = useSearchParams();
  const transferId = params.get("import") ?? "";
  function updateTransferId(id?: string) {
    const next = new URLSearchParams(params);
    if (id) {
      next.set("import", id);
    } else {
      next.delete("import");
    }
    setParams(next, { replace: true });
  }
  const imports = useQuery({
    queryKey: importCardsKey(user.id),
    enabled: user.isAdmin,
    queryFn: async ({ signal }) => {
      const incoming = await readImportCards(signal);
      const previous = cache.getQueryData<ImportCard[]>(
        importCardsKey(user.id),
      );
      if (
        !previous ||
        previous.some((item) => !incoming.some((entry) => item.id === entry.id))
      ) {
        await cache.invalidateQueries({
          queryKey: libraryQueryKey(user.id, "categories"),
        });
      }
      return incoming;
    },
    refetchInterval: (query) =>
      query.state.data?.some((item) => item.progress.phase === 0)
        ? 2500
        : false,
  });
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

  const counts = new Map<string, number>();
  for (const course of categories.data) {
    counts.set(course.title, (counts.get(course.title) ?? 0) + 1);
  }
  const available = new Set(categories.data.map((course) => course.id));
  const cards = [
    ...categories.data.map((course) => ({
      id: course.id,
      title: course.title,
      course,
    })),
    ...(user.isAdmin ? (imports.data ?? []) : [])
      .filter((item) => !available.has(item.id))
      .map((item) => ({
        id: item.id,
        title: item.progress.title,
        transfer: item.progress,
      })),
  ].sort(
    (a, b) =>
      a.title.localeCompare(b.title, i18n.language) || a.id.localeCompare(b.id),
  );

  return (
    <LibrarySurface hasFloatingAction={user.isAdmin}>
      {cards.length ? (
        <LibraryTiles>
          {cards.map((card) => {
            if ("transfer" in card) {
              return (
                <LibraryTile
                  key={card.id}
                  title={card.title}
                  description={null}
                  to={"?import=" + card.id}
                  transfer={card.transfer}
                />
              );
            }
            const category = card.course;
            return (
              <LibraryTile
                key={category.id}
                title={category.title}
                addedAt={
                  user.isAdmin && (counts.get(category.title) ?? 0) > 1
                    ? addedAt(category.createdAt)
                    : undefined
                }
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
                detail={t("library.lessonCount", {
                  count: category.lessonCount,
                })}
                description={category.description}
                to={coursePath(category.id)}
              />
            );
          })}
        </LibraryTiles>
      ) : (
        <LibraryEmpty>{t("library.emptyCourses")}</LibraryEmpty>
      )}
      {user.isAdmin && (
        <>
          <Tooltip title={t("library.addCourse")}>
            <Fab
              color="primary"
              aria-label={t("library.addCourse")}
              aria-haspopup="menu"
              aria-expanded={Boolean(menu)}
              onClick={(event) => setMenu(event.currentTarget)}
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
          <Menu
            anchorEl={menu}
            open={menu !== null}
            onClose={() => setMenu(null)}
          >
            <MenuItem
              onClick={() => {
                setMenu(null);
                setAdding(true);
              }}
            >
              {t("library.addCourse")}
            </MenuItem>
            <MenuItem
              onClick={() => {
                setMenu(null);
                setImporting(true);
              }}
            >
              {t("library.transfer.import")}
            </MenuItem>
          </Menu>
        </>
      )}
      {user.isAdmin && (importing || transferId) && (
        <CourseImportDialog
          user={user.id}
          token={session.requestToken}
          id={transferId}
          onStarted={() => {
            setImporting(false);
            void cache.invalidateQueries({
              queryKey: libraryQueryKey(user.id),
            });
          }}
          onOpenCourse={(id) => void navigate(coursePath(id))}
          onClose={() => {
            setImporting(false);
            updateTransferId();
          }}
        />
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
