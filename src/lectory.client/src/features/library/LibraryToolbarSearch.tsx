import CloseRounded from "@mui/icons-material/CloseRounded";
import SearchRounded from "@mui/icons-material/SearchRounded";
import TuneRounded from "@mui/icons-material/TuneRounded";
import {
  Autocomplete,
  Badge,
  Box,
  ClickAwayListener,
  Grow,
  IconButton,
  InputAdornment,
  Stack,
  TextField,
  Tooltip,
  useMediaQuery,
} from "@mui/material";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useLocation, useNavigate } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import CatalogFiltersDialog from "./CatalogFiltersDialog";
import CatalogFavoritesShortcut from "./CatalogFavoritesShortcut";
import LibrarySearchOption from "./LibrarySearchOption";
import {
  catalogDestination,
  catalogQueryLength,
  readCatalogLocation,
} from "./catalogLocation";
import type { CatalogFilters } from "./courseCatalog";
import {
  libraryQueryKey,
  searchLibrary,
  type LibrarySearchHit,
} from "./libraryApi";
import { coursePath, lessonPath, libraryPath, noteHash } from "./libraryRoutes";
import { useLibrarySearchShortcut } from "./useLibrarySearchShortcut";

export default function LibraryToolbarSearch({ userId }: { userId: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const selection = readCatalogLocation(
    new URLSearchParams(
      location.pathname === libraryPath ? location.search : "",
    ),
  );
  const { filters, query: applied, favorites } = selection;
  const reducedMotion = useMediaQuery("(prefers-reduced-motion: reduce)");
  const [expanded, setExpanded] = useState(false);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [value, setValue] = useState("");
  const [query, setQuery] = useState("");
  const input = useRef<HTMLInputElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  useLibrarySearchShortcut(trigger, input);
  const keyboardSelection = useRef(false);
  const text = value.trim();
  const label = t("library.searchLibrary");
  const results = useQuery({
    queryKey: libraryQueryKey(userId, "search", query),
    queryFn: ({ signal }) => searchLibrary(query, signal),
    enabled: expanded && !filtersOpen && Boolean(query),
    placeholderData: keepPreviousData,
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
    keyboardSelection.current = false;
    if (restoreFocus) {
      trigger.current?.focus();
    }
  }

  function showResults(search: string, selection: CatalogFilters) {
    setFiltersOpen(false);
    close(true);
    void navigate(catalogDestination(search, selection, favorites));
  }

  const filterLabel = t("library.catalog.filters");
  const filterButton = (
    <IconButton
      size="small"
      data-standalone-catalog-filter={!expanded || undefined}
      aria-label={filterLabel}
      aria-haspopup="dialog"
      aria-expanded={filtersOpen}
      onClick={() => setFiltersOpen(true)}
    >
      <Badge
        color="primary"
        variant="dot"
        invisible={!Object.values(filters).some(Boolean)}
      >
        <TuneRounded fontSize="small" />
      </Badge>
    </IconButton>
  );
  const suggestions = results.data ?? [];
  const settled =
    query === text &&
    !results.isPlaceholderData &&
    (results.isSuccess || results.isError);

  return (
    <ClickAwayListener
      onClickAway={() => {
        if (!filtersOpen) {
          close();
        }
      }}
    >
      <Box>
        <Stack direction="row" sx={{ alignItems: "center" }}>
          {!expanded && location.pathname !== libraryPath && (
            <CatalogFavoritesShortcut selection={selection} />
          )}
          {!expanded && <Tooltip title={filterLabel}>{filterButton}</Tooltip>}
          <Tooltip title={label}>
            <IconButton
              ref={trigger}
              aria-label={label}
              aria-keyshortcuts="Control+F Meta+F"
              aria-expanded={expanded}
              size="small"
              onClick={() => {
                setValue(applied);
                setQuery(applied);
                setExpanded(true);
              }}
            >
              <SearchRounded fontSize="small" />
            </IconButton>
          </Tooltip>
        </Stack>
        <Grow
          in={expanded}
          mountOnEnter
          unmountOnExit
          timeout={reducedMotion ? 0 : undefined}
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
              if (
                event.key === "Enter" &&
                event.target === input.current &&
                !event.nativeEvent.isComposing &&
                (text || applied) &&
                !(settled && keyboardSelection.current)
              ) {
                event.preventDefault();
                event.stopPropagation();
                showResults(text, filters);
              }
            }}
          >
            <Autocomplete<LibrarySearchHit, false, true>
              sx={{ flex: 1, minWidth: 0 }}
              size="small"
              forcePopupIcon={false}
              disableClearable
              clearOnBlur={false}
              inputValue={value}
              open={
                expanded &&
                !filtersOpen &&
                Boolean(text) &&
                (settled || suggestions.length > 0)
              }
              options={suggestions}
              filterOptions={(options) => options}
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
                    ? t("study.lessons")
                    : t("library.heading")
              }
              onInputChange={(_, next, reason) => {
                if (reason === "input" || reason === "clear") {
                  keyboardSelection.current = false;
                  setValue(next.slice(0, catalogQueryLength));
                }
              }}
              onHighlightChange={(_, option, reason) => {
                keyboardSelection.current =
                  option !== null && reason === "keyboard";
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
                    <LibrarySearchOption hit={hit} />
                  </li>
                );
              }}
              renderInput={(params) => (
                <TextField
                  {...params}
                  autoFocus
                  inputRef={input}
                  placeholder={label + "…"}
                  slotProps={{
                    ...params.slotProps,
                    input: {
                      ...params.slotProps.input,
                      startAdornment: (
                        <InputAdornment position="start" sx={{ mr: 0.25 }}>
                          <IconButton
                            size="small"
                            aria-label={t("library.catalog.results")}
                            disabled={!text && !applied}
                            onClick={() => showResults(text, filters)}
                          >
                            <SearchRounded fontSize="small" />
                          </IconButton>
                        </InputAdornment>
                      ),
                      endAdornment: (
                        <InputAdornment position="end">
                          {filterButton}
                        </InputAdornment>
                      ),
                    },
                    htmlInput: {
                      ...params.slotProps.htmlInput,
                      "aria-label": label,
                      enterKeyHint: "search",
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
        {filtersOpen && (
          <CatalogFiltersDialog
            userId={userId}
            filters={filters}
            onApply={(selection) =>
              showResults(expanded ? text : applied, selection)
            }
            onClose={() => setFiltersOpen(false)}
          />
        )}
      </Box>
    </ClickAwayListener>
  );
}
