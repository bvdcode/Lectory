import BookmarkBorderRounded from "@mui/icons-material/BookmarkBorderRounded";
import BookmarkRounded from "@mui/icons-material/BookmarkRounded";
import { IconButton, Tooltip } from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import {
  catalogDestination,
  myCoursesPath,
  readCatalogLocation,
} from "./catalogLocation";

export default function CatalogMyCoursesShortcut({
  selection: { scope, query, filters },
}: {
  selection: ReturnType<typeof readCatalogLocation>;
}) {
  const { t } = useTranslation();
  const label = t("profile.learning.myCourses");
  const myCourses = scope === "mine";
  return (
    <Tooltip title={label} disableInteractive>
      <IconButton
        component={Link}
        to={myCourses ? catalogDestination(query, filters) : myCoursesPath}
        color={myCourses ? "primary" : "default"}
        aria-label={label}
        aria-current={myCourses ? "page" : undefined}
      >
        {myCourses ? <BookmarkRounded /> : <BookmarkBorderRounded />}
      </IconButton>
    </Tooltip>
  );
}
