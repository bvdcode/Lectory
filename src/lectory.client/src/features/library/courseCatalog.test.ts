import { expect, test } from "vitest";
import {
  browseCatalog,
  catalogFilterOptions,
  catalogOptions,
  studyShelves,
} from "./courseCatalog";
import type { CatalogEntry } from "./libraryApi";
const empty = { category: "", school: "", tag: "" };
function entry(id: number, values: Partial<CatalogEntry> = {}): CatalogEntry {
  return {
    id: String(id),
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
  const shelves = studyShelves(courses, progress, "en");
  expect(shelves.continuing.map((item) => item.id)).toEqual(["2", "1"]);
  expect(shelves.recommended).toEqual(["3", "7"]);
  expect(studyShelves(courses, [], "en")).toEqual({
    continuing: [],
    recommended: [],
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
