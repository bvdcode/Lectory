import BookmarkBorderRounded from "@mui/icons-material/BookmarkBorderRounded";
import BookmarkRounded from "@mui/icons-material/BookmarkRounded";
import { IconButton } from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import {
  catalogDestination,
  favoritesPath,
  readCatalogLocation,
} from "./catalogLocation";

export default function CatalogFavoritesShortcut({
  selection: { scope, query, filters },
}: {
  selection: ReturnType<typeof readCatalogLocation>;
}) {
  const { t } = useTranslation();
  const label = t("library.catalog.favorites");
  const favorites = scope === "favorites";
  return (
    <IconButton
      component={Link}
      to={favorites ? catalogDestination(query, filters) : favoritesPath}
      color={favorites ? "primary" : "default"}
      aria-label={label}
      aria-current={favorites ? "page" : undefined}
    >
      {favorites ? <BookmarkRounded /> : <BookmarkBorderRounded />}
    </IconButton>
  );
}
