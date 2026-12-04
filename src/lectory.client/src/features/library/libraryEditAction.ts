import type { Theme } from "@mui/material/styles";

export function revealEditAction(theme: Theme) {
  return {
    "@media (hover: hover) and (pointer: fine)": {
      "& [data-edit-action]": {
        opacity: 0,
        pointerEvents: "none",
        transition: theme.transitions.create("opacity"),
      },
      "&:hover [data-edit-action], &:focus-within [data-edit-action]": {
        opacity: 1,
        pointerEvents: "auto",
      },
    },
    "@media (prefers-reduced-motion: reduce)": {
      "& [data-edit-action]": { transition: "none" },
    },
  };
}

export const noteActionPosition = {
  position: "absolute",
  insetInlineEnd: 0,
  insetBlockStart: "50%",
  transform: "translateY(-50%)",
  p: 0.25,
  zIndex: 1,
  bgcolor: "background.default",
  "&:hover": { bgcolor: "background.paper" },
} as const;
