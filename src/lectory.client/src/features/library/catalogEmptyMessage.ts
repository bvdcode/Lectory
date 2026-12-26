import type { CatalogScope } from "./catalogLocation";

export function catalogEmptyMessage(
  scope: CatalogScope,
  query: string,
  hasFilters: boolean,
) {
  if (query) {
    return "library.noResults";
  }
  switch (scope) {
    case "favorites":
      return hasFilters
        ? "library.catalog.noMatches"
        : "library.catalog.emptyFavorites";
    case "completed":
      return hasFilters ? "library.catalog.noMatches" : "profile.learning.empty";
    case "mine":
    case "all":
      return "library.catalog.noMatches";
  }
}
