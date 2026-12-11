import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, test, vi } from "vitest";
import "../../shared/i18n";
import CourseLessons from "./CourseLessons";
import LessonRows from "./LessonRows";
import { libraryQueryKey } from "./libraryApi";

afterEach(cleanup);

test("adding a local video stays in its course with a populated catalog cache", () => {
  const client = new QueryClient();
  const user = {
    id: "admin",
    username: "curator",
    isAdmin: true,
    hasPassword: true,
    openIdLinked: false,
    pictureUrl: null,
  };
  client.setQueryData(libraryQueryKey(user.id, "categories"), [
    { id: "drawing", title: "Drawing" },
    { id: "history", title: "History" },
  ]);
  render(
    <MemoryRouter>
      <QueryClientProvider client={client}>
        <CourseLessons
          editable
          user={user}
          courseId="drawing"
          groups={{ unassigned: [], sections: [] }}
          blocks={[]}
          lessons={[]}
          session={{
            user,
            requestToken: "test",
            setupRequired: false,
            openIdEnabled: false,
            disablePasswordSignIn: false,
          }}
        />
      </QueryClientProvider>
    </MemoryRouter>,
  );
  const picker = screen.getByLabelText("Choose video or audio");
  const open = vi.spyOn(picker, "click");
  fireEvent.click(screen.getByRole("button", { name: "Add lesson" }));
  fireEvent.click(
    screen.getByRole("menuitem", { name: "Choose video or audio" }),
  );
  expect(open).toHaveBeenCalledOnce();
  fireEvent.change(picker, {
    target: {
      files: [new File(["video"], "Ink_study.mp4", { type: "video/mp4" })],
    },
  });
  expect(screen.getByDisplayValue("Ink study")).toBeTruthy();
  expect(screen.queryByRole("combobox")).toBeNull();
  expect(screen.queryByRole("dialog")).toBeNull();
  expect(screen.getByRole("button", { name: "Upload video" })).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
  expect(screen.getByRole("button", { name: "Add lesson" })).toBeTruthy();
});

test("lesson list descriptions keep the text of Markdown without interactive markup", () => {
  render(
    <MemoryRouter>
      <LessonRows
        lessons={[
          {
            id: "intro",
            categoryId: "course",
            categoryTitle: "Course",
            courseHasSensitiveContent: false,
            hasSensitiveContent: false,
            title: "Introduction",
            description:
              "## Topic\n\n**Important** `file_name` [guide](https://example.test).\n\n- First\n- Second\n\n![Diagram](image.png)",
            videoPath: "intro.mp4",
            quizVersion: null,
            isText: false,
            isAudio: false,
            blockId: null,
            updatedAtVersion: null,
            coverVersion: null,
            attachmentCount: 0,
          },
        ]}
      />
    </MemoryRouter>,
  );
  const row = screen.getByRole("link", {
    name: /^Introduction\s+Topic\s+Important file_name guide\.\s+First\s+Second\s+Diagram$/,
  });
  expect(row.querySelector("a, strong, code, h2, ul")).toBeNull();
});
