import { useTranslation } from "react-i18next";
import { useUserPreferences } from "../accounts/userPreferences";

export function useCourseAddedAt() {
  const { t, i18n } = useTranslation();
  const { preferences } = useUserPreferences();
  const dates = new Intl.DateTimeFormat(i18n.resolvedLanguage, {
    dateStyle: "medium",
    timeStyle: "medium",
    timeZone: preferences.timeZone,
  });
  return (createdAt: string) =>
    t("library.courseAddedAt", { date: dates.format(new Date(createdAt)) });
}
