import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";
import { afterEach, expect, test, vi } from "vitest";
import "../../shared/i18n";
import { libraryQueryKey } from "./libraryApi";
import { type Question } from "./quizApi";
import QuizRunner from "./QuizRunner";

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

test("question cards retain earlier answers and grade them together on the last card", async () => {
  const base = "/api/library/lessons/quiz/quiz/version";
  const user = "reader";
  const questions: Question[] = [
    {
      text: "Choose a city",
      choices: [{ text: "Paris" }, { text: "Rome" }],
      multiple: false,
    },
    {
      text: "Choose red and blue",
      choices: [{ text: "Red" }, { text: "Green" }, { text: "Blue" }],
      multiple: true,
    },
  ];
  const client = new QueryClient({
    defaultOptions: { queries: { staleTime: Infinity } },
  });
  client.setQueryData(libraryQueryKey(user, base), questions);
  const fetch = vi
    .fn()
    .mockResolvedValue(
      new Response(JSON.stringify({ correct: 2, total: 2 }), { status: 200 }),
    );
  vi.stubGlobal("fetch", fetch);
  const scrollIntoView = Object.getOwnPropertyDescriptor(
    Element.prototype,
    "scrollIntoView",
  );
  Object.defineProperty(Element.prototype, "scrollIntoView", {
    configurable: true,
    value: vi.fn(),
  });
  try {
    render(
      <QueryClientProvider client={client}>
        <QuizRunner
          base={base}
          id="quiz"
          course="course"
          user={user}
          token="token"
        />
      </QueryClientProvider>,
    );
    expect(screen.getByRole("group", { name: "Choose a city" })).toBeTruthy();
    expect(screen.queryByText("Choose red and blue")).toBeNull();
    expect(screen.getByRole("button", { name: "Next" })).toHaveProperty(
      "disabled",
      true,
    );
    expect(screen.queryByRole("button", { name: "Check answers" })).toBeNull();

    fireEvent.click(screen.getByRole("radio", { name: "Paris" }));
    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    expect(screen.queryByText("Choose a city")).toBeNull();
    expect(
      screen.getByRole("group", { name: "Choose red and blue" }),
    ).toBeTruthy();
    expect(
      screen.getByRole("button", { name: "Check answers" }),
    ).toHaveProperty("disabled", true);
    fireEvent.click(screen.getByRole("checkbox", { name: "Red" }));
    fireEvent.click(screen.getByRole("checkbox", { name: "Blue" }));

    fireEvent.click(screen.getByRole("button", { name: "Back" }));
    expect(screen.getByRole("radio", { name: "Paris" })).toHaveProperty(
      "checked",
      true,
    );
    fireEvent.click(screen.getByRole("button", { name: "Next" }));
    expect(screen.getByRole("checkbox", { name: "Red" })).toHaveProperty(
      "checked",
      true,
    );
    expect(screen.getByRole("checkbox", { name: "Blue" })).toHaveProperty(
      "checked",
      true,
    );
    expect(fetch).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Check answers" }));
    expect((await screen.findByRole("alert")).textContent).toContain("2 of 2");
    await waitFor(() => {
      expect(client.getQueryData(libraryQueryKey(user, "progress"))).toEqual([
        {
          lessonId: "quiz",
          courseId: "course",
          percent: 100,
          lastStudiedAt: expect.any(String),
        },
      ]);
    });
    expect(fetch).toHaveBeenCalledExactlyOnceWith(
      base + "/grade",
      expect.objectContaining({
        method: "POST",
        body: JSON.stringify([[0], [0, 2]]),
      }),
    );
  } finally {
    cleanup();
    client.clear();
    if (scrollIntoView) {
      Object.defineProperty(
        Element.prototype,
        "scrollIntoView",
        scrollIntoView,
      );
    } else {
      Reflect.deleteProperty(Element.prototype, "scrollIntoView");
    }
  }
});
