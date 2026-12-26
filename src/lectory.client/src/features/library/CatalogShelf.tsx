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
import {
  browseCatalog,
  catalogHomeShelves,
  type CatalogFilters,
} from "./courseCatalog";
import CatalogHeading from "./CatalogHeading";
import CatalogShelfError from "./CatalogShelfError";
import { catalogEmptyMessage } from "./catalogEmptyMessage";
import { renderCatalogShelfTile } from "./catalogShelfTileRenderer";
import { catalogMyShelves } from "./catalogMyShelves";
import {
  catalogDestination,
  catalogPageDestination,
  readCatalogLocation,
} from "./catalogLocation";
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
  const personal = scope === "mine";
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
  const showingResults = searching || (scope !== "all" && !personal);
  const noResults = catalogEmptyMessage(scope, query, hasFilters);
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
  const myShelves = useMemo(
    () =>
      catalogMyShelves(
        entries ?? [],
        progress.data ?? [],
        favoriteIds,
        i18n.language,
        columns,
      ),
    [entries, progress.data, favoriteIds, i18n.language, columns],
  );
  const homeShelves = !showingResults && page.page === 1 ? (personal ? myShelves : shelves) : [];
  const showMyCoursesEmpty = personal && !showingResults && !progress.isPending && !bookmarks.isPending && !myShelves.some(({ courses }) => courses.length > 0);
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

  const onHeadingChange = (value: string, selection: CatalogFilters) =>
    void navigate(catalogDestination(value, selection, scope));
  const headingView = (
    <CatalogHeading
      heading={heading}
      query={query}
      filters={filters}
      scope={scope}
      onChange={onHeadingChange}
      hideTitle={personal}
    />
  );
  const tile = (id: string, to = coursePath(id)) => {
    const course = details.get(id);
    const isCompleted =
      progress.data !== undefined &&
      course !== undefined &&
      coursePercent(progress.data, id, course.lessonCount) === 100;
    return renderCatalogShelfTile({
      id,
      to,
      course,
      user,
      token,
      editable,
      names,
      addedAt,
      progress: progress.data,
      completionMedal: completed || isCompleted,
    });
  };
  const pendingImports = imports.filter(
    (item) => !entries?.some((entry) => item.id === entry.id),
  );
  if (catalog.isError) {
    return (
      <CatalogShelfError
        error={catalog.error}
        retry={() => void catalog.refetch()}
      />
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
      {personal && !showingResults && headingView}
      {showMyCoursesEmpty && <LibraryEmpty>{t("profile.learning.emptyMyCourses")}</LibraryEmpty>}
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
      {(entries.length > 0 || showingResults) && (!personal || showingResults) && (
        <Stack component="section" spacing={1.5}>
          {headingView}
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
                onChange={(_, n) => setParams(catalogPageDestination(params, n))}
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
