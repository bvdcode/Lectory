import { Breadcrumbs, Link, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link as RouterLink } from "react-router-dom";
import { categoryPath, libraryPath } from "./libraryRoutes";

export default function LibraryBreadcrumbs({
  current,
  category,
}: {
  current: string;
  category?: { id: string; title: string };
}) {
  const { t } = useTranslation();
  return (
    <Breadcrumbs
      aria-label={t("library.navigation")}
      sx={{ overflowWrap: "anywhere" }}
    >
      <Link component={RouterLink} to={libraryPath} underline="hover">
        {t("library.heading")}
      </Link>
      {category && (
        <Link
          component={RouterLink}
          to={categoryPath(category.id)}
          underline="hover"
        >
          {category.title}
        </Link>
      )}
      <Typography variant="body2" aria-current="page" color="text.secondary">
        {current}
      </Typography>
    </Breadcrumbs>
  );
}
