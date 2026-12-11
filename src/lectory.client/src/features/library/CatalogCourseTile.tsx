import { useTranslation } from "react-i18next";
import type { SessionUser } from "../accounts/accountsApi";
import CourseFavoriteButton from "./CourseFavoriteButton";
import CourseShareButton from "./CourseShareButton";
import { hasCourseConfirmation } from "./courseContentWarning";
import { courseCoverUrl, type Course } from "./libraryApi";
import { LibraryTile } from "./LibraryTiles";

export default function CatalogCourseTile({
  course,
  to,
  user,
  token,
  editable,
  addedAt,
  percent,
  completionMedal,
}: {
  course: Course;
  to: string;
  user: SessionUser;
  token: string;
  editable: boolean;
  addedAt?: string;
  percent?: number;
  completionMedal: boolean;
}) {
  const { t } = useTranslation();
  return (
    <LibraryTile
      to={to}
      title={course.title}
      coverUrl={courseCoverUrl(course)}
      concealCover={
        course.hasSensitiveContent && !hasCourseConfirmation(user, course.id)
      }
      authorName={course.authorName}
      description={course.description}
      addedAt={addedAt}
      percent={percent}
      completionMedal={completionMedal}
      detail={t("library.lessonCount", { count: course.lessonCount })}
      actions={
        <>
          <CourseFavoriteButton
            userId={user.id}
            courseId={course.id}
            token={token}
          />
          {editable && <CourseShareButton course={course} token={token} />}
        </>
      }
    />
  );
}
