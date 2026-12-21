import CloseRounded from "@mui/icons-material/CloseRounded";
import { Button, IconButton, Stack } from "@mui/material";
import { useSnackbar } from "notistack";
import { useEffect, useTransition } from "react";
import { useTranslation } from "react-i18next";
import { useRegisterSW } from "virtual:pwa-register/react";
import { applyAppUpdate } from "./applyAppUpdate";

function UpdateMessage() {
  const { t } = useTranslation();
  return t("pwa.updateAvailable");
}

function UpdateActions({
  onUpdate,
  onClose,
}: {
  onUpdate: () => Promise<boolean>;
  onClose: () => void;
}) {
  const { t } = useTranslation();
  const { enqueueSnackbar } = useSnackbar();
  const [updating, startUpdate] = useTransition();
  return (
    <Stack direction="row" sx={{ alignItems: "center", ml: "auto" }}>
      <Button
        loading={updating}
        onClick={() =>
          startUpdate(async () => {
            if (!(await onUpdate().catch(() => false))) {
              enqueueSnackbar(t("errors.client"), { variant: "error" });
            }
          })
        }
      >
        {t("pwa.update")}
      </Button>
      <IconButton size="small" aria-label={t("common.close")} onClick={onClose}>
        <CloseRounded fontSize="small" />
      </IconButton>
    </Stack>
  );
}

export default function AppUpdatePrompt() {
  const { enqueueSnackbar, closeSnackbar } = useSnackbar();
  const {
    needRefresh: [needRefresh, setNeedRefresh],
    updateServiceWorker,
  } = useRegisterSW({
    immediate: true,
    onNeedReload() {
      setNeedRefresh(true);
    },
  });

  useEffect(() => {
    if (!needRefresh) {
      return;
    }
    const close = () => setNeedRefresh(false);
    const id = enqueueSnackbar(<UpdateMessage />, {
      persist: true,
      action: (
        <UpdateActions
          onUpdate={() => applyAppUpdate(updateServiceWorker)}
          onClose={close}
        />
      ),
    });
    function dismissOnEscape(event: KeyboardEvent) {
      if (event.key === "Escape" && !event.defaultPrevented) {
        close();
      }
    }
    window.addEventListener("keydown", dismissOnEscape);
    return () => {
      window.removeEventListener("keydown", dismissOnEscape);
      closeSnackbar(id);
    };
  }, [
    closeSnackbar,
    enqueueSnackbar,
    needRefresh,
    setNeedRefresh,
    updateServiceWorker,
  ]);

  return null;
}
