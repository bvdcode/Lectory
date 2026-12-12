import {
  Alert,
  Box,
  Button,
  Pagination,
  Stack,
  Typography,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useMemo, useRef } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useSearchParams } from "react-router-dom";
import PageProgress from "../../shared/PageProgress";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import type { SessionUser } from "../accounts/accountsApi";
import { browseCatalog, catalogHomeShelves } from "./courseCatalog";
import CatalogHeading from "./CatalogHeading";
import CatalogCourseTile from "./CatalogCourseTile";
import { catalogDestination, readCatalogLocation } from "./catalogLocation";
import { useCourseFavorites } from "./favoriteApi";
import type { ImportCard } from "./courseTransferApi";
import { LibraryTile, LibraryTiles } from "./LibraryTiles";
import { LibraryEmpty } from "./LibrarySurface";
import {
  catalogKey,
  libraryQueryKey,
  readCatalog,
  readCourseCards,
  findCatalogMatches,
} from "./libraryApi";
import { coursePath } from "./libraryRoutes";
import { coursePercent, useStudyProgress } from "./studyApi";
import { useCourseAddedAt } from "./useCourseAddedAt";
import { useCatalogColumns } from "./useCatalogColumns";

export default function CatalogShelf({
  user,
  token,
  editable,
  imports,
}: {
  user: SessionUser;
  token: string;
  editable: boolean;
  imports: ImportCard[];
}) {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const { query, filters, scope } = readCatalogLocation(params);
  const favorites = scope === "favorites";
  const completed = scope === "completed";
  const heading = useRef<HTMLHeadingElement>(null);
  const columns = useCatalogColumns();
  const addedAt = useCourseAddedAt();
  const progress = useStudyProgress(user.id);
  const catalog = useQuery({
    queryKey: catalogKey(user.id),
    queryFn: ({ signal }) => readCatalog(signal),
  });
  const entries = catalog.data;
  const matches = useQuery({
    queryKey: [...catalogKey(user.id), "matches", query],
    queryFn: ({ signal }) => findCatalogMatches(query, signal),
    enabled: Boolean(query),
  });
  const waitingForMatches = Boolean(query) && matches.isPending;
  const matchedIds = useMemo(() => new Set(matches.data), [matches.data]);
  const bookmarks = useCourseFavorites(user.id);
  const favoriteIds = useMemo(() => new Set(bookmarks.data), [bookmarks.data]);
  const hasFilters = Object.values(filters).some(Boolean);
  const searching = Boolean(query) || hasFilters;
  const showingResults = searching || scope !== "all";
  const noResults =
    favorites && !query && !hasFilters
      ? "library.catalog.emptyFavorites"
      : completed && !searching
        ? "profile.learning.empty"
        : query
          ? "library.noResults"
          : "library.catalog.noMatches";
  const requestedPage = Number(params.get("page"));
  const page = browseCatalog(
    (entries ?? []).filter(
      (entry) =>
        !completed ||
        coursePercent(progress.data, entry.id, entry.lessonCount) === 100,
    ),
    filters,
    requestedPage,
    i18n.language,
    {
      search: query ? { query, matchedIds } : undefined,
      favoriteIds: favorites ? favoriteIds : undefined,
    },
  );
  const shelves = useMemo(
    () =>
      catalogHomeShelves(
        entries ?? [],
        progress.data ?? [],
        i18n.language,
        columns,
      ),
    [entries, progress.data, i18n.language, columns],
  );
  const homeShelves = !showingResults && page.page === 1 ? shelves : [];
  const ids = [
    ...new Set([
      ...page.entries.map((entry) => entry.id),
      ...homeShelves.flatMap(({ courses }) => courses.map(({ id }) => id)),
    ]),
  ].sort();
  const cards = useQuery({
    queryKey: libraryQueryKey(user.id, "courseCards", ...ids),
    enabled: ids.length > 0 && !waitingForMatches,
    queryFn: ({ signal }) => readCourseCards(ids, signal),
  });
  const details = new Map(cards.data?.map((course) => [course.id, course]));
  const listQuery =
    (completed && progress.isError && progress) ||
    (favorites && bookmarks.isError && bookmarks) ||
    cards;
  const names = new Map<string, number>();
  for (const entry of entries ?? []) {
    names.set(entry.title, (names.get(entry.title) ?? 0) + 1);
  }
  const catalogReady = entries !== undefined;
  useEffect(() => {
    if (!catalogReady) {
      return;
    }
    const frame = requestAnimationFrame(() => {
      const target = heading.current;
      if (searching || requestedPage > 1) {
        target?.scrollIntoView({ block: "start" });
      } else {
        target?.closest("[data-library-scroll-surface]")?.scrollTo({ top: 0 });
      }
    });
    return () => cancelAnimationFrame(frame);
  }, [
    catalogReady,
    scope,
    query,
    filters.category,
    filters.school,
    filters.tag,
    requestedPage,
    searching,
  ]);

  function changePage(page: number) {
    const next = new URLSearchParams(params);
    if (page > 1) {
      next.set("page", String(page));
    } else {
      next.delete("page");
    }
    setParams(next);
  }
  function tile(id: string, to = coursePath(id)) {
    const course = details.get(id);
    if (!course) {
      return null;
    }
    return (
      <CatalogCourseTile
        key={id}
        to={to}
        course={course}
        user={user}
        token={token}
        editable={editable}
        completionMedal={completed}
        addedAt={
          user.isAdmin && (names.get(course.title) ?? 0) > 1
            ? addedAt(course.createdAt)
            : undefined
        }
        percent={
          progress.data
            ? coursePercent(progress.data, id, course.lessonCount)
            : undefined
        }
      />
    );
  }
  const pendingImports = imports.filter(
    (item) => !entries?.some((entry) => item.id === entry.id),
  );
  if (catalog.isError) {
    return (
      <Alert
        severity="error"
        action={
          <Button onClick={() => void catalog.refetch()}>
            {t("common.retry")}
          </Button>
        }
      >
        {apiErrorMessage(catalog.error, t)}
      </Alert>
    );
  }
  if (!entries) {
    return <PageProgress />;
  }
  return (
    <>
      {!showingResults && pendingImports.length > 0 && (
        <LibraryTiles columns={columns}>
          {pendingImports.map((item) => (
            <LibraryTile
              key={item.id}
              to={"?import=" + item.id}
              title={item.progress.title}
              transfer={item.progress}
              description={null}
            />
          ))}
        </LibraryTiles>
      )}
      {cards.data &&
        homeShelves.map(
          ({ title, courses }) =>
            courses.length > 0 && (
              <Stack key={title} component="section" spacing={1.5}>
                <Typography component="h2" variant="h5">
                  {t(title)}
                </Typography>
                <LibraryTiles columns={columns}>
                  {courses.map(({ id, to }) => tile(id, to))}
                </LibraryTiles>
              </Stack>
            ),
        )}
      {(entries.length > 0 || showingResults) && (
        <Stack component="section" spacing={1.5}>
          <CatalogHeading
            heading={heading}
            query={query}
            filters={filters}
            scope={scope}
            onChange={(value, selection) =>
              void navigate(catalogDestination(value, selection, scope))
            }
          />
          {matches.isError && (
            <Alert
              severity={page.entries.length ? "warning" : "error"}
              action={
                <Button onClick={() => void matches.refetch()}>
                  {t("common.retry")}
                </Button>
              }
            >
              {t("library.catalog.searchDetailsUnavailable")}
            </Alert>
          )}
          {!waitingForMatches && listQuery.isError ? (
            <Alert
              severity="error"
              action={
                <Button onClick={() => void listQuery.refetch()}>
                  {t("common.retry")}
                </Button>
              }
            >
              {apiErrorMessage(listQuery.error, t)}
            </Alert>
          ) : waitingForMatches ||
            (favorites && bookmarks.isPending) ||
            (completed && progress.isPending) ||
            (page.entries.length > 0 && !cards.data) ? (
            <PageProgress />
          ) : !page.entries.length ? (
            !matches.isError && <LibraryEmpty>{t(noResults)}</LibraryEmpty>
          ) : (
            <LibraryTiles columns={columns}>
              {page.entries.map((entry) => tile(entry.id))}
            </LibraryTiles>
          )}
          {!waitingForMatches && cards.data && page.pages > 1 && (
            <Box sx={{ display: "flex", justifyContent: "center" }}>
              <Pagination
                size={columns > 1 ? "medium" : "small"}
                siblingCount={columns > 1 ? 1 : 0}
                count={page.pages}
                page={page.page}
                onChange={(_, n) => changePage(n)}
              />
            </Box>
          )}
        </Stack>
      )}
      {!entries.length && !pendingImports.length && !showingResults && (
        <LibraryEmpty>{t("library.emptyCourses")}</LibraryEmpty>
      )}
    </>
  );
}
