import { catalogFilterNames, type CatalogFilters } from "./courseCatalog";
import { libraryPath } from "./libraryRoutes";

export const catalogQueryLength = 120;

export function readCatalogLocation(params: URLSearchParams) {
  const filters: CatalogFilters = {
    category: params.get("category")?.trim() ?? "",
    school: params.get("school")?.trim() ?? "",
    tag: params.get("tag")?.trim() ?? "",
  };
  return {
    filters,
    query: params.get("q")?.slice(0, catalogQueryLength).trim() ?? "",
  };
}

export function catalogDestination(query: string, filters: CatalogFilters) {
  const params = new URLSearchParams();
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
