import { expect, test, vi } from "vitest";
import { pushNotification } from "./pushNotification";

const start = "2026-10-01T11:15:00Z";
const event = {
  type: "signIn",
  language: "ru",
  occurredAt: start,
};

test("formats the sign-in on a closed app using the account language", () => {
  const message = pushNotification(event);
  expect(message?.title).toBe("Новый вход");
  expect(message?.options.lang).toBe("ru");
  expect(message?.options.badge).toBe("/icons/lectory-badge-96.png");
  expect(message?.options.body).not.toContain("{{");
});

test("automatic language uses the receiving browser", () => {
  const spy = vi
    .spyOn(navigator, "languages", "get")
    .mockReturnValue(["es-MX"]);
  try {
    expect(pushNotification({ ...event, language: "auto" })?.title).toBe(
      "Nuevo inicio de sesión",
    );
  } finally {
    spy.mockRestore();
  }
});

test("ignores malformed events", () => {
  expect(pushNotification({ ...event, occurredAt: "invalid" })).toBeNull();
  expect(pushNotification({ type: "other" })).toBeNull();
});
