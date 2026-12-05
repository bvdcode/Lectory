import {
  Alert,
  Box,
  Button,
  Pagination,
  Stack,
  Typography,
  useMediaQuery,
} from "@mui/material";
import { useTheme } from "@mui/material/styles";
import { useQuery } from "@tanstack/react-query";
import { useMemo, useRef } from "react";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router-dom";
import PageProgress from "../../shared/PageProgress";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import type { SessionUser } from "../accounts/accountsApi";
import {
  browseCatalog,
  catalogFilterOptions,
  studyShelves,
  type CatalogFilters,
} from "./courseCatalog";
import type { ImportCard } from "./courseTransferApi";
import { LibraryTile, LibraryTiles } from "./LibraryTiles";
import { LibraryEmpty } from "./LibrarySurface";
import {
  catalogKey,
  libraryQueryKey,
  readCatalog,
  readCourseCards,
  courseCoverUrl,
} from "./libraryApi";
import { coursePath, lessonPath } from "./libraryRoutes";
import { coursePercent, useStudyProgress } from "./studyApi";
import { useCourseAddedAt } from "./useCourseAddedAt";

import CatalogFilterBar from "./CatalogFilterBar";

export default function CatalogShelf({
  user,
  imports,
}: {
  user: SessionUser;
  imports: ImportCard[];
}) {
  const { t, i18n } = useTranslation();
  const [params, setParams] = useSearchParams();
  const heading = useRef<HTMLHeadingElement>(null);
  const wide = useMediaQuery(useTheme().breakpoints.up("sm"));
  const addedAt = useCourseAddedAt();
  const progress = useStudyProgress(user.id);
  const catalog = useQuery({
    queryKey: catalogKey(user.id),
    queryFn: ({ signal }) => readCatalog(signal),
  });
  const entries = catalog.data;
  const options = useMemo(
    () => catalogFilterOptions(entries ?? [], i18n.language),
    [entries, i18n.language],
  );
  const filters: CatalogFilters = {
    category: params.get("category") ?? "",
    school: params.get("school") ?? "",
    tag: params.get("tag") ?? "",
  };
  const hasFilters = Object.values(filters).some(Boolean);
  const page = browseCatalog(
    entries ?? [],
    filters,
    Number(params.get("page")),
    i18n.language,
  );
  const shelves = useMemo(
    () => studyShelves(entries ?? [], progress.data ?? [], i18n.language),
    [entries, progress.data, i18n.language],
  );
  const onHome = !hasFilters && page.page === 1;
  const continuing = onHome ? shelves.continuing : [];
  const recommended = onHome ? shelves.recommended : [];
  const ids = [
    ...new Set([
      ...page.entries.map((entry) => entry.id),
      ...continuing.map((entry) => entry.id),
      ...recommended,
    ]),
  ].sort();
  const cards = useQuery({
    queryKey: libraryQueryKey(user.id, "courseCards", ...ids),
    enabled: ids.length > 0,
    queryFn: ({ signal }) => readCourseCards(ids, signal),
  });
  const details = new Map(cards.data?.map((course) => [course.id, course]));
  const names = new Map<string, number>();
  for (const entry of entries ?? []) {
    names.set(entry.title, (names.get(entry.title) ?? 0) + 1);
  }
  function scrollToCatalog() {
    requestAnimationFrame(() =>
      heading.current?.scrollIntoView({ block: "start" }),
    );
  }
  function changePage(page: number) {
    const next = new URLSearchParams(params);
    if (page > 1) {
      next.set("page", String(page));
    } else {
      next.delete("page");
    }
    setParams(next);
    scrollToCatalog();
  }
  function changeFilters(nextFilters: CatalogFilters) {
    const next = new URLSearchParams(params);
    for (const [name, value] of Object.entries(nextFilters)) {
      if (value) {
        next.set(name, value);
      } else {
        next.delete(name);
      }
    }
    if (next.toString() !== params.toString()) {
      next.delete("page");
      setParams(next);
      scrollToCatalog();
    }
  }
  function tile(id: string, to = coursePath(id)) {
    const course = details.get(id);
    if (!course) {
      return null;
    }
    return (
      <LibraryTile
        key={id}
        to={to}
        title={course.title}
        coverUrl={courseCoverUrl(course)}
        authorName={course.authorName}
        description={course.description}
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
        detail={t("library.lessonCount", { count: course.lessonCount })}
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
      {pendingImports.length > 0 && (
        <LibraryTiles>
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
      {continuing.length > 0 && cards.data && (
        <Stack component="section" spacing={1.5}>
          <Typography component="h2" variant="h5">
            {t("library.catalog.resume")}
          </Typography>
          <LibraryTiles>
            {continuing.map(({ id, lesson }) =>
              tile(
                id,
                lesson.percent < 100
                  ? lessonPath(lesson.lessonId)
                  : coursePath(id),
              ),
            )}
          </LibraryTiles>
        </Stack>
      )}
      {recommended.length > 0 && cards.data && (
        <Stack component="section" spacing={1.5}>
          <Typography component="h2" variant="h5">
            {t("library.catalog.recommended")}
          </Typography>
          <LibraryTiles>{recommended.map((id) => tile(id))}</LibraryTiles>
        </Stack>
      )}
      {(entries.length > 0 || hasFilters) && (
        <Stack component="section" spacing={1.5}>
          <CatalogFilterBar
            heading={heading}
            filters={filters}
            options={options}
            onChange={changeFilters}
          />
          {cards.isError ? (
            <Alert
              severity="error"
              action={
                <Button onClick={() => void cards.refetch()}>
                  {t("common.retry")}
                </Button>
              }
            >
              {apiErrorMessage(cards.error, t)}
            </Alert>
          ) : !page.entries.length ? (
            <LibraryEmpty>{t("library.catalog.noMatches")}</LibraryEmpty>
          ) : !cards.data ? (
            <PageProgress />
          ) : (
            <LibraryTiles>
              {page.entries.map((entry) => tile(entry.id))}
            </LibraryTiles>
          )}
          {page.pages > 1 && (
            <Box sx={{ display: "flex", justifyContent: "center" }}>
              <Pagination
                size={wide ? "medium" : "small"}
                siblingCount={wide ? 1 : 0}
                count={page.pages}
                page={page.page}
                onChange={(_, n) => changePage(n)}
              />
            </Box>
          )}
        </Stack>
      )}
      {!entries.length && !pendingImports.length && !hasFilters && (
        <LibraryEmpty>{t("library.emptyCourses")}</LibraryEmpty>
      )}
    </>
  );
}
