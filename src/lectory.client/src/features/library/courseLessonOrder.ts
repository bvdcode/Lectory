import type { Block, Lesson } from "./libraryApi";

export const unassignedLessonAnchor = "course-unassigned";

export function groupCourseLessons(lessons: Lesson[], blocks: Block[]) {
  return {
    unassigned: lessons.filter((lesson) => !lesson.blockId),
    sections: blocks.map((block) => ({
      block,
      lessons: lessons.filter((lesson) => lesson.blockId === block.id),
    })),
  };
}

export function nextCourseLesson(
  id: string,
  lessons: Lesson[],
  blocks: Block[],
) {
  const { unassigned, sections } = groupCourseLessons(lessons, blocks);
  const ordered = [
    ...unassigned,
    ...sections.flatMap((section) => section.lessons),
  ];
  const position = ordered.findIndex((lesson) => lesson.id === id);
  return position < 0 ? undefined : ordered[position + 1];
}
