import { Stack, TextField, Typography } from "@mui/material";
import type { ReactNode, Ref } from "react";

export default function NoteField({
  label,
  placeholder,
  text,
  timecode,
  readOnly,
  autoFocus,
  inline,
  inputRef,
  actions,
  onChange,
  onFocus,
  onSave,
  onCancel,
  children,
}: {
  label: string;
  placeholder?: string;
  text: string;
  timecode?: string;
  readOnly: boolean;
  autoFocus?: boolean;
  inline?: boolean;
  inputRef?: Ref<HTMLTextAreaElement>;
  actions?: ReactNode;
  onChange: (text: string) => void;
  onFocus?: () => void;
  onSave?: () => void;
  onCancel?: () => void;
  children?: ReactNode;
}) {
  return (
    <Stack
      component="form"
      spacing={0.5}
      sx={{ flex: 1, minWidth: 0 }}
      onSubmit={(event) => {
        event.preventDefault();
        onSave?.();
      }}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget)) {
          onSave?.();
        }
      }}
    >
      <TextField
        variant="standard"
        size="small"
        multiline
        minRows={inline ? 1 : 3}
        maxRows={inline ? undefined : 8}
        autoFocus={autoFocus}
        inputRef={inputRef}
        placeholder={placeholder}
        value={text}
        onChange={(event) => onChange(event.target.value)}
        onFocus={onFocus}
        onKeyDown={(event) => {
          if (event.nativeEvent.isComposing) {
            return;
          }
          if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            onSave?.();
          }
          if (event.key === "Escape") {
            event.preventDefault();
            onCancel?.();
          }
        }}
        sx={(theme) => ({
          flex: 1,
          minWidth: 0,
          "& .MuiInputBase-root": inline
            ? { typography: "body2", py: 0.5 }
            : undefined,
          "& textarea": {
            caretColor: "primary.main",
            padding: inline ? 0 : undefined,
            overflowWrap: "anywhere",
          },
          "& textarea::placeholder": {
            fontSize: theme.typography.body2.fontSize,
            color: "text.secondary",
            opacity: 0.9,
          },
          ...theme.applyStyles("dark", {
            "& textarea::placeholder": { opacity: 0.68 },
          }),
        })}
        slotProps={{
          htmlInput: { maxLength: 4000, "aria-label": label, dir: "auto" },
          input: {
            disableUnderline: true,
            readOnly,
            endAdornment: timecode && (
              <Typography
                component="span"
                variant="caption"
                dir="ltr"
                color="text.secondary"
                sx={{
                  alignSelf: "flex-start",
                  marginInlineStart: 1,
                  pt: 0.5,
                }}
              >
                {timecode}
              </Typography>
            ),
          },
        }}
      />
      {actions}
      {children}
    </Stack>
  );
}
