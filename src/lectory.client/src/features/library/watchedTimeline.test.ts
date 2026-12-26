import { expect, test } from "vitest";
import { countedProgress, coursePercent } from "./studyApi";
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

test("brief playback does not count toward lesson or course progress", () => {
  const watched = watchedPercent([0, 1000], 100000);
  expect(watched).toBe(1);
  expect(countedProgress(watched)).toBe(0);
  expect(countedProgress(2)).toBe(2);

  const brief = { courseId: "course", percent: 1 };
  const started = { courseId: "course", percent: 3 };
  expect(coursePercent([brief], "course", 1)).toBe(0);
  expect(coursePercent([brief, started], "course", 2)).toBe(1);
  expect(coursePercent([started], "course", 1)).toBe(3);
  expect(coursePercent([{ courseId: "course", percent: 4 }], "course", 2)).toBe(
    2,
  );
  expect(
    coursePercent([{ courseId: "course", percent: 56 }], "course", 354),
  ).toBe(1);
});
