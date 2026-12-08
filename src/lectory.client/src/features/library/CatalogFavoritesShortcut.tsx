import BookmarkBorderRounded from "@mui/icons-material/BookmarkBorderRounded";
import BookmarkRounded from "@mui/icons-material/BookmarkRounded";
import { Fab, IconButton, Tooltip } from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import {
  catalogDestination,
  favoritesPath,
  readCatalogLocation,
} from "./catalogLocation";

export default function CatalogFavoritesShortcut({
  selection: { favorites, query, filters },
  floating = false,
}: {
  selection: ReturnType<typeof readCatalogLocation>;
  floating?: boolean;
}) {
  const { t } = useTranslation();
  const label = t("library.catalog.favorites");
  const link = {
    component: Link,
    to: favorites ? catalogDestination(query, filters) : favoritesPath,
    size: "small",
    "aria-label": label,
    "aria-current": favorites ? "page" : undefined,
  } as const;
  const icon = favorites ? (
    <BookmarkRounded fontSize="small" />
  ) : (
    <BookmarkBorderRounded fontSize="small" />
  );
  return (
    <Tooltip title={label} disableInteractive={floating}>
      {floating ? (
        <Fab {...link} color="primary">
          {icon}
        </Fab>
      ) : (
        <IconButton {...link} color={favorites ? "primary" : "default"}>
          {icon}
        </IconButton>
      )}
    </Tooltip>
  );
}
