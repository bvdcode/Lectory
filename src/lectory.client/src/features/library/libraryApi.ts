import { fetchApi } from "../../shared/apiRequest";
import { changeAccount } from "../accounts/accountsApi";

export type Category = {
  id: string;
  title: string;
  description: string | null;
  lessonCount: number;
};

export type Lesson = {
  id: string;
  categoryId: string;
  categoryTitle: string;
  title: string;
  description: string | null;
  videoPath: string | null;
};

type CategoryShelf = { category: Category; lessons: Lesson[] };

export type CategoryInput = {
  title: string;
  description: string;
};

export type LessonInput = CategoryInput & {
  categoryId: string;
  videoPath: string;
};

const api = "/api/library";
export const libraryApiKey = ["library"];
export const libraryQueryKey = (userId: string, ...scope: string[]) => [
  ...libraryApiKey,
  userId,
  ...scope,
];

async function read<T>(path: string, signal: AbortSignal): Promise<T> {
  return (await fetchApi(`${api}/${path}`, { signal })).json();
}

export const readCategories = (signal: AbortSignal) =>
  read<Category[]>("categories", signal);

export const readCategory = (id: string, signal: AbortSignal) =>
  read<CategoryShelf>(`categories/${id}`, signal);

export const readLesson = (id: string, signal: AbortSignal) =>
  read<Lesson>(`lessons/${id}`, signal);

export const readMediaFiles = (signal: AbortSignal) =>
  read<string[]>("files", signal);

export const videoUrl = (id: string) => `${api}/lessons/${id}/video`;

export async function saveItem(
  collection: "categories" | "lessons",
  token: string,
  input: CategoryInput | LessonInput,
  id?: string,
): Promise<{ id: string }> {
  const response = await fetchApi(`${api}/${collection}${id ? `/${id}` : ""}`, {
    method: id ? "PUT" : "POST",
    headers: { "Content-Type": "application/json", "X-CSRF-Token": token },
    body: JSON.stringify(input),
  });
  return response.json();
}

export const deleteItem = (
  collection: "categories" | "lessons",
  id: string,
  token: string,
) => changeAccount(`${api}/${collection}/${id}`, token, "DELETE");

export function matchesSearch(
  item: { title: string; description: string | null },
  filter: string,
) {
  return [item.title, item.description].some((text) =>
    text?.toLocaleLowerCase().includes(filter),
  );
}
