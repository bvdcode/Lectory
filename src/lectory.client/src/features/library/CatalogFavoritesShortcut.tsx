import BookmarkBorderRounded from "@mui/icons-material/BookmarkBorderRounded";
import BookmarkRounded from "@mui/icons-material/BookmarkRounded";
import { IconButton, Tooltip } from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import {
  catalogDestination,
  favoritesPath,
  readCatalogLocation,
} from "./catalogLocation";

export default function CatalogFavoritesShortcut({
  selection: { favorites, query, filters },
}: {
  selection: ReturnType<typeof readCatalogLocation>;
}) {
  const { t } = useTranslation();
  const label = t("library.catalog.favorites");
  return (
    <Tooltip title={label}>
      <IconButton
        component={Link}
        to={favorites ? catalogDestination(query, filters) : favoritesPath}
        size="small"
        color={favorites ? "primary" : "default"}
        aria-label={label}
        aria-current={favorites ? "page" : undefined}
      >
        {favorites ? (
          <BookmarkRounded fontSize="small" />
        ) : (
          <BookmarkBorderRounded fontSize="small" />
        )}
      </IconButton>
    </Tooltip>
  );
}
