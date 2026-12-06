import { useQuery } from "@tanstack/react-query";
import { fetchApi } from "../../shared/apiRequest";
import { libraryQueryKey } from "./libraryApi";

const path = "/api/library/favorites";

export const favoritesKey = (userId: string) =>
  libraryQueryKey(userId, "favorites");

export function useCourseFavorites(userId: string, enabled = true) {
  return useQuery({
    queryKey: favoritesKey(userId),
    queryFn: async ({ signal }): Promise<string[]> =>
      (await fetchApi(path, { signal })).json(),
    enabled,
    retry: false,
  });
}

export async function writeFavorite(
  course: string,
  token: string,
  saved: boolean,
) {
  await fetchApi(path + "/" + encodeURIComponent(course), {
    method: saved ? "PUT" : "DELETE",
    headers: { "X-CSRF-Token": token },
  });
}
