import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, expect, test, vi } from "vitest";
import "../../shared/i18n";
import { UserPreferencesContext } from "./userPreferences";
import WhisperHistory from "./WhisperHistory";

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const at = "2026-12-15T10:00:00Z";
const log = "/api/admin/whisper/log";

function setup() {
  const client = new QueryClient();
  const fetch = vi.fn(async (path: string, init?: RequestInit) => {
    if (path === log) {
      return Response.json(
        [
          "Saved",
          "Processing",
          "Queued",
          "NoAudio",
          "Failed",
          "NoSpeech",
          "UncertainSpeech",
        ].map((status) => ({
          lessonId: status,
          status,
          title: "Lesson " + status,
          at,
          language: null,
          detail: null,
          segments: null,
        })),
      );
    }
    if (path === "/api/admin/whisper/languages") {
      return Response.json(["en", "ru", "he"]);
    }
    if (path.endsWith("/retry") && init?.method === "POST") {
      return new Response(null, { status: 202 });
    }
    throw new Error(path);
  });
  vi.stubGlobal("fetch", fetch);
  render(
    <MemoryRouter>
      <QueryClientProvider client={client}>
        <UserPreferencesContext.Provider
          value={{
            preferences: {
              language: "en",
              timeZone: "UTC",
              playbackMuted: "false",
            },
            changePreference: vi.fn(),
          }}
        >
          <WhisperHistory requestToken="test-token" disabled={false} />
        </UserPreferencesContext.Provider>
      </QueryClientProvider>
    </MemoryRouter>,
  );
  return fetch;
}

test("only eligible lessons can be queued and cancel never posts", async () => {
  const fetch = setup();
  const buttons = await screen.findAllByRole("button", {
    name: /Regenerate subtitles/,
  });
  expect(buttons).toHaveLength(4);
  fireEvent.click(screen.getByRole("button", { name: /Lesson Failed$/ }));
  const dialog = within(await screen.findByRole("dialog"));
  expect(dialog.getByRole("combobox").getAttribute("value")).toBe("Auto");
  fireEvent.click(dialog.getByText("Cancel"));
  await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  expect(fetch.mock.calls.some(([path]) => path.endsWith("/retry"))).toBe(
    false,
  );
});

test.each([null, "ru"])(
  "retries the selected lesson with language %s",
  async (language) => {
    const fetch = setup();
    fireEvent.click(
      await screen.findByRole("button", { name: /Lesson Saved$/ }),
    );
    const dialog = within(await screen.findByRole("dialog"));
    if (language) {
      fireEvent.keyDown(dialog.getByRole("combobox"), { key: "ArrowDown" });
      fireEvent.click(await screen.findByRole("option", { name: "Russian" }));
    }
    fireEvent.click(dialog.getByRole("button", { name: "Retry" }));
    await waitFor(() =>
      expect(fetch).toHaveBeenCalledWith(
        log + "/Saved/retry",
        expect.objectContaining({
          method: "POST",
          body: JSON.stringify({ at, language }),
          headers: expect.objectContaining({ "X-CSRF-Token": "test-token" }),
        }),
      ),
    );
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  },
);
