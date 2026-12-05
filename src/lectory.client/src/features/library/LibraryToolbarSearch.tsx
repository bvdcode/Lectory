import CloseRounded from "@mui/icons-material/CloseRounded";
import SearchRounded from "@mui/icons-material/SearchRounded";
import {
  Autocomplete,
  Box,
  ClickAwayListener,
  Grow,
  IconButton,
  Stack,
  TextField,
  Tooltip,
  Typography,
  useMediaQuery,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import {
  libraryQueryKey,
  searchLibrary,
  type LibrarySearchHit,
} from "./libraryApi";
import { coursePath, lessonPath, noteHash } from "./libraryRoutes";

export default function LibraryToolbarSearch({ userId }: { userId: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const reducedMotion = useMediaQuery("(prefers-reduced-motion: reduce)");
  const [expanded, setExpanded] = useState(false);
  const [value, setValue] = useState("");
  const [query, setQuery] = useState("");
  const input = useRef<HTMLInputElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const text = value.trim();
  const label = t("library.searchLibrary");
  const results = useQuery({
    queryKey: libraryQueryKey(userId, "search", query),
    queryFn: ({ signal }) => searchLibrary(query, signal),
    enabled: expanded && Boolean(query) && query === text,
    gcTime: 0,
    retry: false,
  });

  useEffect(() => {
    const timeout = window.setTimeout(() => setQuery(text), 240);
    return () => window.clearTimeout(timeout);
  }, [text]);

  function close(restoreFocus = false) {
    setExpanded(false);
    setValue("");
    setQuery("");
    if (restoreFocus) {
      trigger.current?.focus();
    }
  }

  return (
    <ClickAwayListener onClickAway={() => close()}>
      <Box>
        <Tooltip title={label}>
          <IconButton
            ref={trigger}
            aria-label={label}
            aria-expanded={expanded}
            size="small"
            onClick={() => setExpanded(true)}
            sx={{ width: 36, height: 36 }}
          >
            <SearchRounded fontSize="small" />
          </IconButton>
        </Tooltip>
        <Grow
          in={expanded}
          mountOnEnter
          unmountOnExit
          timeout={reducedMotion ? 0 : undefined}
          onEntered={() => input.current?.focus()}
        >
          <Stack
            direction="row"
            spacing={0.5}
            sx={(theme) => ({
              position: "absolute",
              insetBlock: 0,
              insetInlineEnd: { xs: 0, sm: theme.spacing(6.5) },
              width: {
                xs: "100%",
                sm: `min(32rem, calc(100% - ${theme.spacing(6.5)}))`,
              },
              zIndex: 2,
              alignItems: "center",
              bgcolor: "background.paper",
              transformOrigin:
                theme.direction === "rtl" ? "left center" : "right center",
            })}
            onKeyDownCapture={(event) => {
              if (event.key === "Escape") {
                event.preventDefault();
                event.stopPropagation();
                close(true);
              }
            }}
          >
            <Autocomplete<LibrarySearchHit>
              sx={{ flex: 1, minWidth: 0 }}
              size="small"
              forcePopupIcon={false}
              clearOnBlur={false}
              value={null}
              inputValue={value}
              open={expanded && Boolean(text)}
              options={text === query ? (results.data ?? []) : []}
              filterOptions={(options) => options}
              loading={query !== text || results.isFetching}
              loadingText={t("common.loading")}
              noOptionsText={
                results.error
                  ? apiErrorMessage(results.error, t)
                  : t("library.noResults")
              }
              getOptionLabel={(hit) => hit.title}
              getOptionKey={(hit) => hit.noteId ?? hit.lessonId ?? hit.courseId}
              groupBy={(hit) =>
                hit.noteId
                  ? t("study.notes")
                  : hit.lessonId
                    ? t("quiz.lessons")
                    : t("library.heading")
              }
              onInputChange={(_, next, reason) => {
                if (reason === "input" || reason === "clear") {
                  setValue(next.slice(0, 120));
                }
              }}
              onChange={(_, match) => {
                if (match) {
                  const path = match.lessonId
                    ? lessonPath(match.lessonId)
                    : coursePath(match.courseId);
                  close(true);
                  void navigate(
                    path + (match.noteId ? noteHash(match.noteId) : ""),
                  );
                }
              }}
              renderOption={(props, hit) => {
                const { key, ...option } = props;
                return (
                  <li key={key} {...option}>
                    <Stack sx={{ minWidth: 0 }}>
                      <Typography variant="body2" noWrap dir="auto">
                        {hit.title}
                      </Typography>
                      {hit.context && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                          noWrap
                          dir="auto"
                        >
                          {hit.context}
                        </Typography>
                      )}
                      {hit.match && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                          noWrap
                          dir="auto"
                        >
                          {hit.match}
                        </Typography>
                      )}
                    </Stack>
                  </li>
                );
              }}
              renderInput={(params) => (
                <TextField
                  {...params}
                  inputRef={input}
                  placeholder={label}
                  slotProps={{
                    ...params.slotProps,
                    htmlInput: {
                      ...params.slotProps.htmlInput,
                      "aria-label": label,
                    },
                  }}
                />
              )}
            />
            <Tooltip title={t("common.close")}>
              <IconButton
                size="small"
                aria-label={t("common.close")}
                onClick={() => close(true)}
              >
                <CloseRounded fontSize="small" />
              </IconButton>
            </Tooltip>
          </Stack>
        </Grow>
      </Box>
    </ClickAwayListener>
  );
}
