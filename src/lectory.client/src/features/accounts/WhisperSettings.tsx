import {
  Alert,
  Autocomplete,
  Button,
  CircularProgress,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { fetchApi } from "../../shared/apiRequest";
import { changeAccount } from "./accountsApi";
import WhisperHistory from "./WhisperHistory";

const path = "/api/admin/whisper";
const settingsKey = ["whisper-settings"];
type Settings = {
  url: string;
  model: string;
  prompt: string;
  batchSize: number;
};

async function readSettings(signal: AbortSignal): Promise<Settings> {
  return (await fetchApi(path, { signal })).json();
}

async function readModels(
  url: string,
  token: string,
  signal: AbortSignal,
): Promise<string[]> {
  const response = await fetchApi(path + "/models", {
    method: "POST",
    body: JSON.stringify({ url }),
    headers: { "Content-Type": "application/json", "X-CSRF-Token": token },
    signal,
  });
  return response.json();
}

export default function WhisperSettings({
  requestToken,
}: {
  requestToken: string;
}) {
  const { t } = useTranslation();
  const id = useId();
  const client = useQueryClient();
  const [draft, setDraft] = useState<Settings | null>(null);
  const [modelsOpen, setModelsOpen] = useState(false);
  const settings = useQuery({
    queryKey: settingsKey,
    queryFn: ({ signal }) => readSettings(signal),
    gcTime: 0,
    retry: false,
  });
  const value = draft ?? settings.data;
  const url = value?.url.trim() ?? "";
  const models = useQuery({
    queryKey: [...settingsKey, "models", url],
    queryFn: ({ signal }) => readModels(url, requestToken, signal),
    enabled: modelsOpen && Boolean(url),
    staleTime: 60_000,
    gcTime: 0,
    retry: false,
    refetchOnWindowFocus: false,
  });
  const save = useMutation({
    mutationFn: (input: Settings) =>
      changeAccount(path, requestToken, "PUT", input),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: settingsKey, exact: true });
      setDraft(null);
    },
  });
  const run = useMutation({
    mutationFn: () => changeAccount(path + "/run", requestToken, "POST"),
    onMutate: () => save.reset(),
  });
  const actionError = save.error ?? run.error;
  const changed =
    value &&
    (url !== settings.data?.url ||
      value.model.trim() !== settings.data?.model ||
      value.prompt.trim() !== settings.data?.prompt ||
      value.batchSize !== settings.data?.batchSize);

  function edit(next: Settings) {
    setDraft(next);
    save.reset();
    run.reset();
  }

  return (
    <Stack component="section" aria-labelledby={id} spacing={1.5}>
      <Typography component="h2" variant="h6" id={id}>
        {t("whisper.title")}
      </Typography>
      {settings.isPending && (
        <CircularProgress size={24} aria-label={t("common.loading")} />
      )}
      {settings.isError && (
        <Alert
          severity="error"
          action={
            <Button color="inherit" onClick={() => void settings.refetch()}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(settings.error, t)}
        </Alert>
      )}
      {value && (
        <Stack
          component="form"
          spacing={1.5}
          onSubmit={(event) => {
            event.preventDefault();
            if (changed && !save.isPending) {
              save.mutate({
                url,
                model: value.model.trim(),
                prompt: value.prompt.trim(),
                batchSize: value.batchSize,
              });
            }
          }}
        >
          <Stack direction={{ xs: "column", sm: "row" }} spacing={1.5}>
            <TextField
              size="small"
              fullWidth
              type="url"
              label={t("whisper.url")}
              value={value.url}
              disabled={save.isPending}
              onChange={(event) => edit({ ...value, url: event.target.value })}
              slotProps={{ htmlInput: { dir: "ltr", maxLength: 2048 } }}
            />
            <Autocomplete
              size="small"
              fullWidth
              freeSolo
              disableClearable
              forcePopupIcon
              openText={t("whisper.model")}
              closeText={t("common.close")}
              open={modelsOpen}
              onOpen={() => setModelsOpen(true)}
              onClose={() => setModelsOpen(false)}
              loading={models.isFetching}
              loadingText={t("common.loading")}
              options={models.data ?? []}
              value={value.model}
              inputValue={value.model}
              disabled={save.isPending}
              onInputChange={(_, model) => edit({ ...value, model })}
              filterOptions={(options) => options}
              renderInput={(params) => (
                <TextField
                  {...params}
                  label={t("whisper.model")}
                  helperText={models.error && apiErrorMessage(models.error, t)}
                  slotProps={{
                    ...params.slotProps,
                    htmlInput: {
                      ...params.slotProps.htmlInput,
                      dir: "ltr",
                      maxLength: 256,
                    },
                  }}
                />
              )}
            />
          </Stack>
          <Stack direction={{ xs: "column", sm: "row" }} spacing={1.5}>
            <TextField
              fullWidth
              size="small"
              label={t("whisper.prompt")}
              multiline
              minRows={2}
              maxRows={5}
              value={value.prompt}
              disabled={save.isPending}
              onChange={(event) =>
                edit({ ...value, prompt: event.target.value })
              }
              slotProps={{ htmlInput: { maxLength: 4000 } }}
            />
            <TextField
              size="small"
              type="number"
              label={t("whisper.batchSize")}
              value={value.batchSize || ""}
              required
              disabled={save.isPending}
              onChange={(event) =>
                edit({ ...value, batchSize: Number(event.target.value) })
              }
              slotProps={{ htmlInput: { min: 1, max: 100, step: 1 } }}
              sx={{ width: { sm: "12rem" }, flexShrink: 0 }}
            />
          </Stack>
          {actionError && (
            <Alert severity="error">{apiErrorMessage(actionError, t)}</Alert>
          )}
          <Stack
            direction="row"
            useFlexGap
            sx={{
              alignItems: "center",
              justifyContent: "flex-end",
              flexWrap: "wrap",
            }}
            spacing={1}
          >
            {(save.isSuccess || run.isSuccess) && (
              <Typography variant="body2" color="success.main" role="status">
                {run.isSuccess ? t("whisper.runQueued") : t("common.saved")}
              </Typography>
            )}
            <Stack
              direction="row"
              useFlexGap
              spacing={0.5}
              sx={{ flexWrap: "wrap", justifyContent: "flex-end" }}
            >
              <Button
                type="button"
                loading={run.isPending}
                disabled={!url || changed || save.isPending}
                onClick={() => run.mutate()}
              >
                {t("whisper.runNow")}
              </Button>
              <Button
                type="submit"
                loading={save.isPending}
                disabled={!changed}
              >
                {t("common.save")}
              </Button>
            </Stack>
          </Stack>
        </Stack>
      )}
      <WhisperHistory
        requestToken={requestToken}
        disabled={!url || changed || save.isPending}
      />
    </Stack>
  );
}
