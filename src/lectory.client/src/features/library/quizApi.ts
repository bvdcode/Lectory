import { fetchApi } from "../../shared/apiRequest";
export type Choice = { text?: string | null; image?: string | null };
export type Question = {
  text: string;
  image?: string | null;
  choices: Choice[];
  multiple: boolean;
};
export type AuthoredQuestion = Omit<Question, "multiple"> & {
  correct: number[];
};
export type QuizDocument = { title: string; questions: AuthoredQuestion[] };
export const quizPath = (id: string, version: string) =>
  `/api/library/lessons/${id}/quiz/${version}`;
export const imageUrl = (base: string, name: string) =>
  base + "/image?name=" + encodeURIComponent(name);
export async function loadQuiz<T>(
  path: string,
  signal: AbortSignal,
): Promise<T> {
  return (await fetchApi(path, { signal })).json();
}
export async function importQuiz(
  course: string,
  token: string,
  file: File,
  assets: File[],
  hasSensitiveContent: boolean,
  id?: string,
  previous?: string | null,
): Promise<{ id: string }> {
  const params = new URLSearchParams();
  if (id && previous) {
    params.set("lesson", id);
    params.set("previous", previous);
  }
  const form = new FormData();
  form.set("file", file);
  form.set("hasSensitiveContent", String(hasSensitiveContent));
  for (const asset of assets) {
    form.append("assets", asset);
  }
  return (
    await fetchApi(`/api/library/categories/${course}/quizzes?${params}`, {
      method: "POST",
      headers: { "X-CSRF-Token": token },
      body: form,
    })
  ).json();
}
export async function grade(
  base: string,
  token: string,
  answers: number[][],
): Promise<{ correct: number; total: number }> {
  return (
    await fetchApi(base + "/grade", {
      method: "POST",
      headers: { "X-CSRF-Token": token, "Content-Type": "application/json" },
      body: JSON.stringify(answers),
    })
  ).json();
}
