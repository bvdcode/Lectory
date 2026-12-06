import { useEffect, type RefObject } from "react";

export function useLibrarySearchShortcut(
  trigger: RefObject<HTMLButtonElement | null>,
  input: RefObject<HTMLInputElement | null>,
) {
  useEffect(() => {
    function find(event: KeyboardEvent) {
      if (
        event.defaultPrevented ||
        event.isComposing ||
        event.altKey ||
        event.shiftKey ||
        (!event.ctrlKey && !event.metaKey) ||
        (event.key.toLowerCase() !== "f" && event.code !== "KeyF")
      ) {
        return;
      }
      const button = trigger.current;
      if (!button || button.closest('[aria-hidden="true"]')) {
        return;
      }

      event.preventDefault();
      if (button.getAttribute("aria-expanded") === "true" && input.current) {
        input.current.focus();
      } else {
        button.click();
      }
    }

    window.addEventListener("keydown", find);
    return () => window.removeEventListener("keydown", find);
  }, [input, trigger]);
}
