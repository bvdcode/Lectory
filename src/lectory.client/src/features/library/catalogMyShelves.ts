import type { CatalogEntry } from "./libraryApi";
import { coursePath, lessonPath } from "./libraryRoutes";
import { coursePercent, type LessonProgress } from "./studyApi";
import { studyShelves } from "./courseCatalog";

export function catalogMyShelves(
  entries: CatalogEntry[],
  progress: LessonProgress[],
  favoriteIds: ReadonlySet<string>,
  language: string,
  limit: number,
) {
  const { continuing } = studyShelves(entries, progress, language, limit);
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
      title: "profile.learning.completed",
      courses: entries
        .filter(
          (entry) =>
            coursePercent(progress, entry.id, entry.lessonCount) === 100,
        )
        .map(({ id }) => id)
        .map(courseLink),
    },
    {
      title: "library.catalog.favorites",
      courses: entries
        .filter((entry) => favoriteIds.has(entry.id))
        .map(({ id }) => id)
        .map(courseLink),
    },
  ] as const;
}
