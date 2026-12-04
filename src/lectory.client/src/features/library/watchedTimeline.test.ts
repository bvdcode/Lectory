import { expect, test } from "vitest";
import { coursePercent } from "./studyApi";
import { mergeWatched, watchedPercent } from "./watchedTimeline";

test("rewatching and seeking only credit distinct played intervals", () => {
  const played: TimeRanges = {
    length: 2,
    start: (i) => [0.2, 9][i],
    end: (i) => [0.8, 9.2][i],
  };
  const watched = mergeWatched([0, 1000], played, 10000);
  expect(watched).toEqual([0, 1000, 9000, 9200]);
  expect(watchedPercent(watched, 10000)).toBe(12);
  expect(watchedPercent([0, 8999], 10000)).toBe(89);
  expect(watchedPercent([0, 9000], 10000)).toBe(100);
});

test("course completion includes unstarted and partially watched lessons", () => {
  const lessons = [
    { lessonId: "a", courseId: "first", percent: 100 },
    { lessonId: "b", courseId: "first", percent: 40 },
    { lessonId: "c", courseId: "other", percent: 100 },
  ];
  expect(coursePercent(lessons, "first", 3)).toBe(46);
  expect(coursePercent(lessons, "empty", 0)).toBe(0);
  expect(coursePercent(lessons, "other", 1)).toBe(100);
});
