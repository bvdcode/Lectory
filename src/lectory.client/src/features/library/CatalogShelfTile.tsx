import type { SessionUser } from "../accounts/accountsApi";
import CatalogCourseTile from "./CatalogCourseTile";
import type { Course } from "./libraryApi";
import { coursePercent, type LessonProgress } from "./studyApi";

export type CatalogShelfTileProps = {
  id: string;
  to: string;
  course?: Course;
  user: SessionUser;
  token: string;
  editable: boolean;
  names: ReadonlyMap<string, number>;
  addedAt: (value: string) => string;
  progress?: LessonProgress[];
  completionMedal: boolean;
};

export default function CatalogShelfTile({
  id,
  to,
  course,
  user,
  token,
  editable,
  names,
  addedAt,
  progress,
  completionMedal,
}: CatalogShelfTileProps) {
  if (!course) {
    return null;
  }
  return (
    <CatalogCourseTile
      to={to}
      course={course}
      user={user}
      token={token}
      editable={editable}
      completionMedal={completionMedal}
      addedAt={
        user.isAdmin && (names.get(course.title) ?? 0) > 1
          ? addedAt(course.createdAt)
          : undefined
      }
      percent={
        progress ? coursePercent(progress, id, course.lessonCount) : undefined
      }
    />
  );
}
