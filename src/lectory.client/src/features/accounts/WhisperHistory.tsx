import ReplayIcon from "@mui/icons-material/Replay";
import {
  Alert,
  Autocomplete,
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  IconButton,
  Link,
  List,
  ListItem,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Link as RouterLink } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { fetchApi } from "../../shared/apiRequest";
import { lessonPath } from "../library/libraryRoutes";
import { changeAccount } from "./accountsApi";
import { useUserPreferences } from "./userPreferences";
import { whisperHistoryKey } from "./whisperHistoryQuery";

type Entry = {
  lessonId: string;
  title: string;
  at: string;
  status:
    | "Queued"
    | "Processing"
    | "Saved"
    | "NoSpeech"
    | "UncertainSpeech"
    | "NoAudio"
    | "Skipped"
    | "Failed"
    | "Interrupted";
  language: string | null;
  segments: number | null;
  detail: string | null;
};

const path = "/api/admin/whisper";
const pageSize = 100;

async function readHistory(
  offset: number,
  signal: AbortSignal,
): Promise<Entry[]> {
  const query = offset ? `?offset=${offset}` : "";
  return (await fetchApi(path + "/log" + query, { signal })).json();
}

async function readLanguages(signal: AbortSignal): Promise<string[]> {
  return (await fetchApi(path + "/languages", { signal })).json();
}

export default function WhisperHistory({
  requestToken,
  disabled,
}: {
  requestToken: string;
  disabled: boolean;
}) {
  const { t, i18n } = useTranslation();
  const { preferences } = useUserPreferences();
  const [selected, setSelected] = useState<Entry | null>(null);
  const [language, setLanguage] = useState("auto");
  const client = useQueryClient();
  const history = useInfiniteQuery({
    queryKey: whisperHistoryKey,
    initialPageParam: 0,
    queryFn: ({ signal, pageParam }) => readHistory(pageParam, signal),
    getNextPageParam: (page, _, offset) =>
      page.length === pageSize ? offset + page.length : undefined,
    gcTime: 0,
    retry: false,
  });
  const codes = useQuery({
    queryKey: ["whisper-languages"],
    queryFn: ({ signal }) => readLanguages(signal),
    enabled: selected !== null,
    staleTime: Infinity,
    retry: false,
  });
  const retry = useMutation({
    mutationFn: (entry: Entry) =>
      changeAccount(
        `${path}/log/${entry.lessonId}/retry`,
        requestToken,
        "POST",
        { at: entry.at, language: language === "auto" ? null : language },
      ),
    onSuccess: () => {
      setSelected(null);
      void client.invalidateQueries({ queryKey: whisperHistoryKey });
    },
  });
  const formatter = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: "short",
    timeStyle: "short",
    timeZone: preferences.timeZone,
  });
  const languages = new Intl.DisplayNames(i18n.language, { type: "language" });
  const name = (code: string) =>
    code === "auto" ? t("profile.autoLanguage") : (languages.of(code) ?? code);
  const options = [
    "auto",
    ...[...(codes.data ?? [])].sort((a, b) =>
      name(a).localeCompare(name(b), i18n.language),
    ),
  ];
  const entries = history.data?.pages.flat();

  return (
    <Stack spacing={0.5}>
      <Typography component="h3" variant="subtitle1">
        {t("whisper.history")}
      </Typography>
      {history.isError && (
        <Alert severity="error">{apiErrorMessage(history.error, t)}</Alert>
      )}
      {entries?.length === 0 && (
        <Typography variant="body2" color="text.secondary">
          {t("whisper.empty")}
        </Typography>
      )}
      <List disablePadding>
        {entries?.map((entry) => (
          <ListItem key={entry.lessonId} disableGutters divider>
            <Stack
              spacing={0.5}
              sx={{ width: "100%", minWidth: 0, overflowWrap: "anywhere" }}
            >
              <Stack
                direction="row"
                useFlexGap
                spacing={1}
                sx={{ alignItems: "center", flexWrap: "wrap" }}
              >
                <Link
                  component={RouterLink}
                  to={lessonPath(entry.lessonId)}
                  variant="body2"
                >
                  <bdi>{entry.title}</bdi>
                </Link>
                <Chip
                  size="small"
                  label={t(`whisper.status.${entry.status}`)}
                  color={
                    entry.status === "Saved"
                      ? "success"
                      : entry.status === "Failed"
                        ? "error"
                        : "default"
                  }
                />
                <Typography
                  component="time"
                  dateTime={entry.at}
                  variant="caption"
                  color="text.secondary"
                >
                  {formatter.format(new Date(entry.at))}
                </Typography>
              </Stack>
              {entry.segments !== null && entry.language && (
                <Typography variant="body2" color="text.secondary">
                  {languages.of(entry.language)} ·{" "}
                  {t("whisper.segments", { count: entry.segments })}
                </Typography>
              )}
              {entry.detail && (
                <Typography variant="body2" color="text.secondary">
                  <bdi>{entry.detail}</bdi>
                </Typography>
              )}
            </Stack>
            {entry.status !== "Processing" &&
              entry.status !== "Queued" &&
              entry.status !== "NoAudio" && (
                <Tooltip title={disabled ? "" : t("whisper.regenerate")}>
                  <IconButton
                    size="small"
                    disabled={disabled}
                    aria-label={t("whisper.regenerate") + " · " + entry.title}
                    onClick={() => {
                      retry.reset();
                      setLanguage("auto");
                      setSelected(entry);
                    }}
                  >
                    <ReplayIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              )}
          </ListItem>
        ))}
      </List>
      {history.hasNextPage && (
        <Button
          loading={history.isFetchingNextPage}
          onClick={() => void history.fetchNextPage()}
        >
          {t("whisper.more")}
        </Button>
      )}
      <Dialog
        open={selected !== null}
        maxWidth="xs"
        slotProps={{ paper: { sx: { m: 2, width: 1 } } }}
        onClose={() => {
          if (!retry.isPending) {
            setSelected(null);
          }
        }}
      >
        <DialogTitle>{t("whisper.regenerate")}</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography variant="body2" sx={{ overflowWrap: "anywhere" }}>
              <bdi>{selected?.title}</bdi>
            </Typography>
            <Autocomplete
              size="small"
              disableClearable
              disabled={retry.isPending}
              loading={codes.isFetching}
              loadingText={t("common.loading")}
              openText={t("profile.language")}
              closeText={t("common.close")}
              noOptionsText={t("whisper.noLanguage")}
              value={language}
              options={options}
              getOptionLabel={name}
              onChange={(_, next) => setLanguage(next)}
              renderInput={(params) => (
                <TextField {...params} label={t("profile.language")} />
              )}
            />
            {codes.error && (
              <Alert
                severity="error"
                action={
                  <Button color="inherit" onClick={() => void codes.refetch()}>
                    {t("common.retry")}
                  </Button>
                }
              >
                {apiErrorMessage(codes.error, t)}
              </Alert>
            )}
            {retry.error && (
              <Alert severity="error">{apiErrorMessage(retry.error, t)}</Alert>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button
            color="inherit"
            disabled={retry.isPending}
            onClick={() => setSelected(null)}
          >
            {t("common.cancel")}
          </Button>
          <Button
            variant="contained"
            loading={retry.isPending}
            disabled={disabled || !selected}
            onClick={() => {
              if (selected) {
                retry.mutate(selected);
              }
            }}
          >
            {t("common.retry")}
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
