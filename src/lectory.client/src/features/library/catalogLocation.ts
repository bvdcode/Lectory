import { catalogFilterNames, type CatalogFilters } from "./courseCatalog";
import { libraryPath } from "./libraryRoutes";

export const catalogQueryLength = 120;
export const myCoursesPath = `${libraryPath}?mine=1`;
export type CatalogScope = "all" | "mine" | "favorites" | "completed";

export function readCatalogLocation(params: URLSearchParams) {
  const filters: CatalogFilters = {
    category: params.get("category")?.trim() ?? "",
    school: params.get("school")?.trim() ?? "",
    tag: params.get("tag")?.trim() ?? "",
  };
  return {
    filters,
    query: params.get("q")?.slice(0, catalogQueryLength).trim() ?? "",
    scope: catalogScope(params),
  };
}

export function catalogDestination(
  query: string,
  filters: CatalogFilters,
  scope: CatalogScope = "all",
) {
  const params = new URLSearchParams();
  if (scope !== "all") {
    params.set(scope, "1");
  }
  if (query.trim()) {
    params.set("q", query.trim());
  }
  for (const name of catalogFilterNames) {
    if (filters[name].trim()) {
      params.set(name, filters[name].trim());
    }
  }
  const search = params.toString();
  return search ? `${libraryPath}?${search}` : libraryPath;
}

export function catalogPageDestination(params: URLSearchParams, page: number) {
  const next = new URLSearchParams(params);
  if (page > 1) {
    next.set("page", String(page));
  } else {
    next.delete("page");
  }
  return next;
}

function catalogScope(params: URLSearchParams): CatalogScope {
  if (params.get("mine") === "1") {
    return "mine";
  }
  if (params.get("favorites") === "1") {
    return "favorites";
  }
  return params.get("completed") === "1" ? "completed" : "all";
}
