import type { SessionUser } from "../accounts/accountsApi";

export type CourseConfirmationKey = `sensitive-course-${string}`;

export function courseConfirmationKey(id: string): CourseConfirmationKey {
  return `sensitive-course-${id.toLowerCase()}`;
}

export function hasCourseConfirmation(user: SessionUser, id: string) {
  return user.preferences?.[courseConfirmationKey(id)] === "true";
}

export const concealedImageStyle = {
  filter: "blur(2rem)",
  transform: "scale(1.25)",
};
