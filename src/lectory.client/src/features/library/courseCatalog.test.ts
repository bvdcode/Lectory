import { expect, test } from "vitest";
import {
  browseCatalog,
  catalogFilterOptions,
  catalogOptions,
  recentlyAddedCourses,
  studyShelves,
} from "./courseCatalog";
import type { CatalogEntry } from "./libraryApi";
const empty = { category: "", school: "", tag: "" };
function entry(id: number, values: Partial<CatalogEntry> = {}): CatalogEntry {
  return {
    id: String(id),
    createdAt: new Date(id * 1000).toISOString(),
    title: "Course " + id,
    lessonCount: 2,
    category: null,
    authorName: null,
    tags: null,
    ...values,
  };
}
test("a large catalog has stable bounded pages and combined case-insensitive filters", () => {
  const courses = Array.from({ length: 125 }, (_, i) =>
    entry(
      i + 1,
      i % 2 ? {} : { category: "Art", authorName: "School", tags: ["Ink"] },
    ),
  );
  const pages = Array.from({ length: 11 }, (_, i) =>
    browseCatalog(courses, empty, i + 1, "en"),
  );
  expect(pages.map((page) => page.entries.length)).toEqual([
    ...Array<number>(10).fill(12),
    5,
  ]);
  expect(
    new Set(pages.flatMap((page) => page.entries.map((item) => item.id))).size,
  ).toBe(125);
  expect(
    browseCatalog(
      courses,
      { category: "art", school: "school", tag: "ink" },
      999,
      "en",
    ).entries.map((item) => item.id),
  ).toEqual(["121", "123", "125"]);
  expect(catalogOptions(courses, "en")).toEqual({
    category: ["Art"],
    school: ["School"],
    tag: ["Ink"],
  });
});

test("recent courses fill the available columns in creation order", () => {
  const courses = [
    entry(1, { createdAt: "2026-12-05T16:00:00Z" }),
    entry(2, { createdAt: "2026-12-02T16:00:00Z" }),
    entry(3, { createdAt: "2026-12-04T16:00:00Z" }),
    entry(4, { createdAt: "2026-12-04T16:00:00Z", lessonCount: 0 }),
  ];
  expect(recentlyAddedCourses(courses, 2)).toEqual(["1", "3"]);
  expect(recentlyAddedCourses(courses, 4)).toEqual(["1", "3", "4", "2"]);
  expect(recentlyAddedCourses([], 4)).toEqual([]);
  expect(courses.map(({ id }) => id)).toEqual(["1", "2", "3", "4"]);
});
test("personal shelves use latest activity and skip completed courses, duplicate titles and unrelated recommendations", () => {
  const courses = [
    entry(1, { category: "Art" }),
    entry(2, { tags: ["Ink"] }),
    entry(3, { category: "art", tags: ["ink"] }),
    entry(4),
    entry(5, { title: "Course 2", tags: ["Ink"] }),
    entry(6, { lessonCount: 1, authorName: "School" }),
    entry(7, { authorName: "School" }),
  ];
  const progress = [1, 2, 6].map((id) => ({
    courseId: String(id),
    lessonId: "lesson" + id,
    percent: id === 6 ? 100 : 50,
    lastStudiedAt: new Date(id * 1000).toISOString(),
  }));
  const shelves = studyShelves(courses, progress, "en", 4);
  expect(shelves.continuing.map((item) => item.id)).toEqual(["2", "1"]);
  expect(shelves.recommended).toEqual(["3", "7"]);
  expect(studyShelves(courses, progress, "en", 1)).toEqual({
    continuing: [shelves.continuing[0]],
    recommended: ["3"],
  });
  expect(studyShelves(courses, [], "en", 4)).toEqual({
    continuing: [],
    recommended: [],
  });
});

test("personal shelves ignore 1% playback and keep a real lesson in large courses", () => {
  const courses = [
    entry(1, { category: "Art" }),
    entry(2, { category: "Art" }),
    entry(3, { category: "Programming" }),
    entry(4, { lessonCount: 354, category: "Art" }),
  ];
  const progress = {
    courseId: "1",
    lessonId: "a",
    percent: 1,
    lastStudiedAt: "2026-12-08T10:00:00Z",
  };
  expect(studyShelves(courses, [progress], "en", 4)).toEqual({
    continuing: [],
    recommended: [],
  });
  const largeCourseProgress = { ...progress, courseId: "4", percent: 56 };
  expect(studyShelves(courses, [largeCourseProgress], "en", 4)).toEqual({
    continuing: [{ id: "4", lesson: largeCourseProgress }],
    recommended: ["1", "2"],
  });
  const started = { ...progress, percent: 4 };
  const brief = {
    ...progress,
    lessonId: "b",
    lastStudiedAt: "2026-12-08T10:01:00Z",
  };
  expect(studyShelves(courses, [started, brief], "en", 4)).toEqual({
    continuing: [{ id: "1", lesson: started }],
    recommended: ["2", "4"],
  });
});

test("filters only display labels that narrow the catalog", () => {
  const classified = entry(1, {
    authorName: "School",
    category: "Art",
    tags: ["Ink", "Design"],
  });
  const sameSchool = entry(2, {
    authorName: "school",
    category: "art",
    tags: ["ink"],
  });
  expect(catalogFilterOptions([classified, sameSchool], "en")).toEqual({
    school: [],
    category: [],
    tag: ["Design", "ink"],
  });
  expect(catalogFilterOptions([classified, entry(3)], "en")).toEqual({
    school: ["School"],
    category: ["Art"],
    tag: ["Design", "Ink"],
  });
});

test("3D search ranks catalog matches first, then courses connected by shared tags", () => {
  const courses = [
    entry(1, {
      title: "3D",
      category: "Graphics",
      tags: ["Blender", "Rendering"],
    }),
    entry(2, {
      title: "Blender 3D basics",
      category: "Graphics",
      tags: ["Blender"],
    }),
    entry(3, {
      title: "Texturing",
      category: "Graphics",
      tags: ["3D-modeling", "Materials"],
    }),
    entry(4, {
      title: "Animation tools",
      category: "Graphics",
      tags: ["Motion"],
    }),
    entry(5, {
      title: "A first render",
      category: "Graphics",
      tags: ["blender", "Rendering"],
    }),
    entry(6, {
      title: "Building game assets",
      category: "Games",
      tags: ["Materials"],
    }),
    entry(7, {
      title: "A shader course",
      category: "Graphics",
      tags: ["Rendering"],
    }),
    entry(8, {
      title: "Motion design",
      category: "Graphics",
      tags: ["Motion"],
    }),
    entry(9, { title: "Python", category: "Code" }),
  ];
  const initial = { query: "3D", matchedIds: new Set<string>() };
  expect(
    browseCatalog(courses, empty, 1, "en", { search: initial }).entries.map(
      ({ id }) => id,
    ),
  ).toEqual(["1", "2", "3", "5", "7", "6"]);
  const deep = { ...initial, matchedIds: new Set(["3", "4"]) };
  expect(
    browseCatalog(courses, empty, 1, "en", { search: deep }).entries.map(
      ({ id }) => id,
    ),
  ).toEqual(["1", "2", "3", "4", "5", "7", "6", "8"]);
  expect(
    browseCatalog(courses, { ...empty, category: "games" }, 1, "en", {
      search: deep,
    }).entries.map(({ id }) => id),
  ).toEqual(["6"]);
  expect(
    browseCatalog(courses, empty, 1, "en", {
      search: deep,
      favoriteIds: new Set(["3", "5", "8", "9"]),
    }).entries.map(({ id }) => id),
  ).toEqual(["3", "5", "8"]);
  expect(
    browseCatalog(courses, empty, 1, "en", { favoriteIds: new Set() }).entries,
  ).toEqual([]);
});
