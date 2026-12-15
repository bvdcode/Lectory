import {
  Alert,
  Chip,
  Link,
  List,
  ListItem,
  Stack,
  Typography,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Link as RouterLink } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { fetchApi } from "../../shared/apiRequest";
import { lessonPath } from "../library/libraryRoutes";
import { useUserPreferences } from "./userPreferences";
import { whisperHistoryKey } from "./whisperHistoryQuery";

type Entry = {
  lessonId: string;
  title: string;
  at: string;
  status:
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

async function readHistory(signal: AbortSignal): Promise<Entry[]> {
  return (await fetchApi("/api/admin/whisper/log", { signal })).json();
}

export default function WhisperHistory() {
  const { t, i18n } = useTranslation();
  const { preferences } = useUserPreferences();
  const history = useQuery({
    queryKey: whisperHistoryKey,
    queryFn: ({ signal }) => readHistory(signal),
    gcTime: 0,
    retry: false,
  });
  const formatter = new Intl.DateTimeFormat(i18n.language, {
    dateStyle: "short",
    timeStyle: "short",
    timeZone: preferences.timeZone,
  });
  const languages = new Intl.DisplayNames(i18n.language, { type: "language" });

  return (
    <Stack spacing={0.5}>
      <Typography component="h3" variant="subtitle1">
        {t("whisper.history")}
      </Typography>
      {history.isError && (
        <Alert severity="error">{apiErrorMessage(history.error, t)}</Alert>
      )}
      {history.data?.length === 0 && (
        <Typography variant="body2" color="text.secondary">
          {t("whisper.empty")}
        </Typography>
      )}
      <List disablePadding>
        {history.data?.map((entry) => (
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
          </ListItem>
        ))}
      </List>
    </Stack>
  );
}
