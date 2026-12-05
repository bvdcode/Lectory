import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Collapse,
  Pagination,
  Stack,
  TextField,
  Typography,
  useMediaQuery,
} from "@mui/material";
import TuneRounded from "@mui/icons-material/TuneRounded";
import { useTheme } from "@mui/material/styles";
import { useQuery } from "@tanstack/react-query";
import { useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useSearchParams } from "react-router-dom";
import PageProgress from "../../shared/PageProgress";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import type { SessionUser } from "../accounts/accountsApi";
import {
  browseCatalog,
  catalogOptions,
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

const dimensions = ["category", "school", "tag"] as const;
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
  const [filtersOpen, setFiltersOpen] = useState(false);
  const wide = useMediaQuery(useTheme().breakpoints.up("sm"));
  const addedAt = useCourseAddedAt();
  const progress = useStudyProgress(user.id);
  const catalog = useQuery({
    queryKey: catalogKey(user.id),
    queryFn: ({ signal }) => readCatalog(signal),
  });
  const entries = catalog.data;
  const options = useMemo(
    () => catalogOptions(entries ?? [], i18n.language),
    [entries, i18n.language],
  );
  const filters: CatalogFilters = {
    category: params.get("category") ?? "",
    school: params.get("school") ?? "",
    tag: params.get("tag") ?? "",
  };
  const active = dimensions.filter((name) => filters[name]);
  const available = dimensions.filter(
    (name) => options[name].length || filters[name],
  );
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
  const onHome = !active.length && page.page === 1;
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
  function change(name: keyof CatalogFilters | "page", value: string) {
    const next = new URLSearchParams(params);
    next.delete("page");
    if (value && (name !== "page" || value !== "1")) {
      next.set(name, value);
    } else {
      next.delete(name);
    }
    setParams(next);
    if (name === "page") {
      requestAnimationFrame(() =>
        heading.current?.scrollIntoView({ block: "start" }),
      );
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
      {available.length > 0 && (
        <Stack spacing={0.5}>
          {!wide && available.length > 0 && (
            <Button
              size="small"
              sx={{ alignSelf: "flex-end" }}
              startIcon={<TuneRounded />}
              aria-expanded={filtersOpen}
              aria-controls="course-filters"
              onClick={() => setFiltersOpen(!filtersOpen)}
            >
              {t("library.catalog.filters")}
              {active.length > 0 && ` (${active.length})`}
            </Button>
          )}
          <Collapse in={wide || filtersOpen} unmountOnExit>
            <Stack
              id="course-filters"
              direction={{ xs: "column", sm: "row" }}
              spacing={1}
              sx={{ py: 0.5 }}
            >
              {available.map((name) => (
                <Autocomplete
                  key={name}
                  size="small"
                  sx={{ flex: 1, minWidth: 0, maxWidth: { sm: 320 } }}
                  options={options[name]}
                  value={filters[name] || null}
                  onChange={(_, value) => change(name, value ?? "")}
                  renderInput={(props) => (
                    <TextField
                      {...props}
                      label={t(`library.catalog.${name}`)}
                    />
                  )}
                />
              ))}
            </Stack>
          </Collapse>
        </Stack>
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
      {(entries.length > 0 || active.length > 0) && (
        <Stack component="section" spacing={1.5}>
          <Typography component="h1" variant="h5" ref={heading}>
            {t("library.catalog.all")}
          </Typography>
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
                onChange={(_, n) => change("page", String(n))}
              />
            </Box>
          )}
        </Stack>
      )}
      {!entries.length && !pendingImports.length && !active.length && (
        <LibraryEmpty>{t("library.emptyCourses")}</LibraryEmpty>
      )}
    </>
  );
}
