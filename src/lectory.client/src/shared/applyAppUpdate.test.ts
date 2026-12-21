import { afterEach, expect, test, vi } from "vitest";
import { applyAppUpdate } from "./applyAppUpdate";

afterEach(() => {
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

function setup(state: ServiceWorkerState) {
  const worker = Object.assign(new EventTarget(), { state });
  const registration = {
    waiting: state === "installed" ? worker : null,
    active: worker,
  };
  const reload = vi.fn();
  const activate = vi.fn(async () => {});
  vi.stubGlobal("navigator", {
    serviceWorker: { getRegistration: async () => registration },
  });
  vi.stubGlobal("window", { location: { reload } });
  function change(next: ServiceWorkerState) {
    worker.state = next;
    worker.dispatchEvent(new Event("statechange"));
  }
  return { activate, reload, change };
}

test("reloads the requesting window if the update is already active", async () => {
  const { activate, reload } = setup("activated");
  await applyAppUpdate(activate);
  expect(activate).not.toHaveBeenCalled();
  expect(reload).toHaveBeenCalledOnce();
});

test("waits for activation even when the window has no controller", async () => {
  const { activate, reload, change } = setup("installed");
  const update = applyAppUpdate(activate);
  await vi.waitFor(() => expect(activate).toHaveBeenCalledOnce());
  change("activating");
  expect(reload).not.toHaveBeenCalled();
  change("activated");
  await update;
  change("redundant");
  expect(reload).toHaveBeenCalledOnce();
});

test("handles activation finishing while the update message is sent", async () => {
  const { activate, reload, change } = setup("installed");
  activate.mockImplementation(async () => change("activated"));
  await applyAppUpdate(activate);
  expect(reload).toHaveBeenCalledOnce();
});

test("leaves the window open when the update becomes redundant", async () => {
  const { activate, reload, change } = setup("installed");
  activate.mockImplementation(async () => change("redundant"));
  await expect(applyAppUpdate(activate)).resolves.toBe(false);
  expect(reload).not.toHaveBeenCalled();
});

test("stops waiting when the update never activates", async () => {
  vi.useFakeTimers();
  const { activate, reload, change } = setup("installed");
  const update = applyAppUpdate(activate);
  await vi.advanceTimersByTimeAsync(30_000);
  await expect(update).resolves.toBe(false);
  change("activated");
  expect(reload).not.toHaveBeenCalled();
});
