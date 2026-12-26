import type { CatalogEntry } from "./libraryApi";
import { coursePath, lessonPath } from "./libraryRoutes";
import {
  countedCourseProgress,
  countedProgress,
  type LessonProgress,
} from "./studyApi";

export const catalogFilterNames = ["category", "school", "tag"] as const;
export type CatalogFilters = { category: string; school: string; tag: string };
type CatalogSearch = { query: string; matchedIds: ReadonlySet<string> };
type CatalogSelection = {
  search?: CatalogSearch;
  favoriteIds?: ReadonlySet<string>;
};
export const catalogPageSize = 12;
const key = (value?: string | null) => value?.trim().toLowerCase() ?? "";

export function recentlyAddedCourses(entries: CatalogEntry[], limit: number) {
  return [...entries]
    .sort(
      (a, b) =>
        Date.parse(b.createdAt) - Date.parse(a.createdAt) ||
        a.id.localeCompare(b.id),
    )
    .slice(0, limit)
    .map(({ id }) => id);
}

export function catalogHomeShelves(
  entries: CatalogEntry[],
  progress: LessonProgress[],
  language: string,
  limit: number,
) {
  const { continuing, recommended } = studyShelves(
    entries,
    progress,
    language,
    limit,
  );
  const courseLink = (id: string) => ({ id, to: coursePath(id) });
  return [
    {
      title: "library.catalog.resume",
      courses: continuing.map(({ id, lesson }) => ({
        id,
        to: lesson.percent < 100 ? lessonPath(lesson.lessonId) : coursePath(id),
      })),
    },
    {
      title: "library.catalog.recent",
      courses: recentlyAddedCourses(entries, limit).map(courseLink),
    },
    {
      title: "library.catalog.recommended",
      courses: recommended.map(courseLink),
    },
  ] as const;
}

function uniqueLabels(values: string[], language: string) {
  return [...new Map(values.map((label) => [key(label), label])).values()].sort(
    (a, b) => a.localeCompare(b, language),
  );
}
export function catalogOptions(entries: CatalogEntry[], language: string) {
  return {
    category: uniqueLabels(
      entries.flatMap((item) => (item.category ? [item.category] : [])),
      language,
    ),
    school: uniqueLabels(
      entries.flatMap((item) => (item.authorName ? [item.authorName] : [])),
      language,
    ),
    tag: uniqueLabels(
      entries.flatMap((item) => item.tags ?? []),
      language,
    ),
  };
}
export function catalogFilterOptions(
  entries: CatalogEntry[],
  language: string,
) {
  const options = catalogOptions(entries, language);
  return {
    category: usefulLabels(options.category, (label) =>
      entries.every((entry) => key(entry.category) === key(label)),
    ),
    school: usefulLabels(options.school, (label) =>
      entries.every((entry) => key(entry.authorName) === key(label)),
    ),
    tag: usefulLabels(options.tag, (label) =>
      entries.every((entry) =>
        entry.tags?.some((tag) => key(tag) === key(label)),
      ),
    ),
  };
}

function usefulLabels(
  labels: string[],
  includesEveryCourse: (label: string) => boolean,
) {
  const [only] = labels;
  return labels.length === 1 && includesEveryCourse(only) ? [] : labels;
}

export function browseCatalog(
  entries: CatalogEntry[],
  filters: CatalogFilters,
  requested: number,
  language: string,
  { search, favoriteIds }: CatalogSelection = {},
) {
  const collator = new Intl.Collator(language, { numeric: true });
  const compare = (a: CatalogEntry, b: CatalogEntry) =>
    collator.compare(a.title, b.title) || a.id.localeCompare(b.id);
  const candidates = search ? rankSearch(entries, search, compare) : entries;
  const matches = candidates.filter(
    (item) =>
      (!favoriteIds || favoriteIds.has(item.id)) &&
      (!filters.school || key(item.authorName) === key(filters.school)) &&
      (!filters.category || key(item.category) === key(filters.category)) &&
      (!filters.tag || item.tags?.some((tag) => key(tag) === key(filters.tag))),
  );
  if (!search) {
    matches.sort(compare);
  }
  const pages = Math.ceil(matches.length / catalogPageSize);
  const page = Number.isSafeInteger(requested)
    ? Math.max(1, Math.min(pages, requested))
    : 1;
  return {
    page,
    pages,
    entries: matches.slice(
      (page - 1) * catalogPageSize,
      page * catalogPageSize,
    ),
  };
}

function rankSearch(
  entries: CatalogEntry[],
  search: CatalogSearch,
  compare: (a: CatalogEntry, b: CatalogEntry) => number,
) {
  const query = key(search.query);
  const strengths = new Map<string, number>();
  const direct = entries.flatMap((entry) => {
    const score = directMatchScore(entry, query);
    if (score === 0 && !search.matchedIds.has(entry.id)) {
      return [];
    }
    const strength = Math.max(score, 1);
    for (const tag of entry.tags ?? []) {
      const normalized = key(tag);
      strengths.set(
        normalized,
        Math.max(strengths.get(normalized) ?? 0, strength),
      );
    }
    return [{ entry, score: strength }];
  });
  const directIds = new Set(direct.map(({ entry }) => entry.id));
  const related = entries
    .filter((entry) => !directIds.has(entry.id))
    .flatMap((entry) => {
      const tags = new Set(entry.tags?.map(key));
      const score = [...tags].reduce(
        (sum, tag) => sum + (strengths.get(tag) ?? 0),
        0,
      );
      return score > 0 ? [{ entry, score }] : [];
    });
  const byScore = (a: (typeof direct)[number], b: (typeof direct)[number]) =>
    b.score - a.score || compare(a.entry, b.entry);
  return [...direct.sort(byScore), ...related.sort(byScore)].map(
    ({ entry }) => entry,
  );
}

function directMatchScore(entry: CatalogEntry, query: string) {
  const title = key(entry.title);
  if (title === query) {
    return 5;
  }
  if (title.includes(query)) {
    return 4;
  }
  if (entry.tags?.some((tag) => key(tag).includes(query))) {
    return 3;
  }
  if (
    key(entry.category).includes(query) ||
    key(entry.authorName).includes(query)
  ) {
    return 2;
  }
  return 0;
}
export function studyShelves(
  entries: CatalogEntry[],
  progress: LessonProgress[],
  language: string,
  limit: number,
) {
  const studied = new Map<string, { sum: number; latest: LessonProgress }>();
  for (const entry of progress) {
    const percent = countedProgress(entry.percent);
    if (!percent) {
      continue;
    }
    const old = studied.get(entry.courseId);
    studied.set(entry.courseId, {
      sum: (old?.sum ?? 0) + percent,
      latest:
        old &&
        Date.parse(old.latest.lastStudiedAt) > Date.parse(entry.lastStudiedAt)
          ? old.latest
          : entry,
    });
  }
  const categories = new Set<string>(),
    schools = new Set<string>(),
    tags = new Set<string>(),
    titles = new Set<string>();
  const continuing = entries
    .flatMap((entry) => {
      const history = studied.get(entry.id);
      if (!history) {
        return [];
      }
      const percent = countedCourseProgress(history.sum, entry.lessonCount);
      if (!entry.lessonCount) {
        return [];
      }
      if (entry.category) {
        categories.add(key(entry.category));
      }
      if (entry.authorName) {
        schools.add(key(entry.authorName));
      }
      for (const tag of entry.tags ?? []) {
        tags.add(key(tag));
      }
      titles.add(key(entry.title));
      return percent < 100 ? [{ id: entry.id, lesson: history.latest }] : [];
    })
    .sort(
      (a, b) =>
        Date.parse(b.lesson.lastStudiedAt) -
          Date.parse(a.lesson.lastStudiedAt) || a.id.localeCompare(b.id),
    )
    .slice(0, limit);

  const recommended = entries
    .flatMap((entry) => {
      if (!entry.lessonCount || titles.has(key(entry.title))) {
        return [];
      }
      const score =
        Number(categories.has(key(entry.category))) * 2 +
        Number(schools.has(key(entry.authorName))) +
        (entry.tags ?? []).filter((tag) => tags.has(key(tag))).length;
      return score ? [{ entry, score }] : [];
    })
    .sort(
      (a, b) =>
        b.score - a.score ||
        a.entry.title.localeCompare(b.entry.title, language) ||
        a.entry.id.localeCompare(b.entry.id),
    )
    .filter(({ entry }) => {
      const title = key(entry.title);
      if (titles.has(title)) {
        return false;
      }
      titles.add(title);
      return true;
    })
    .slice(0, limit)
    .map(({ entry }) => entry.id);
  return { continuing, recommended };
}
