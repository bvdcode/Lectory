import type { CatalogEntry } from "./libraryApi";
import type { LessonProgress } from "./studyApi";

export const catalogFilterNames = ["category", "school", "tag"] as const;
export type CatalogFilters = { category: string; school: string; tag: string };
export const catalogPageSize = 12;
const shelfSize = 3;
const key = (value?: string | null) => value?.trim().toLowerCase() ?? "";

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
) {
  const collator = new Intl.Collator(language, { numeric: true });
  const matches = entries
    .filter(
      (item) =>
        (!filters.school || key(item.authorName) === key(filters.school)) &&
        (!filters.category || key(item.category) === key(filters.category)) &&
        (!filters.tag ||
          item.tags?.some((tag) => key(tag) === key(filters.tag))),
    )
    .sort(
      (a, b) => collator.compare(a.title, b.title) || a.id.localeCompare(b.id),
    );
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
export function studyShelves(
  entries: CatalogEntry[],
  progress: LessonProgress[],
  language: string,
) {
  const studied = new Map<string, { sum: number; latest: LessonProgress }>();
  for (const entry of progress) {
    if (entry.percent <= 0) {
      continue;
    }
    const old = studied.get(entry.courseId);
    studied.set(entry.courseId, {
      sum: (old?.sum ?? 0) + entry.percent,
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
      return history.sum < 100 * entry.lessonCount
        ? [{ id: entry.id, lesson: history.latest }]
        : [];
    })
    .sort(
      (a, b) =>
        Date.parse(b.lesson.lastStudiedAt) -
          Date.parse(a.lesson.lastStudiedAt) || a.id.localeCompare(b.id),
    )
    .slice(0, shelfSize);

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
    .slice(0, shelfSize)
    .map(({ entry }) => entry.id);
  return { continuing, recommended };
}
