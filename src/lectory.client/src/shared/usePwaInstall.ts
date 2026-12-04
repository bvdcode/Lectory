import { useMediaQuery, useTheme } from "@mui/material";
import { useSnackbar } from "notistack";
import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";

interface InstallEvent extends Event {
  prompt(): Promise<{ outcome: "accepted" | "dismissed" }>;
}

declare global {
  interface WindowEventMap {
    beforeinstallprompt: InstallEvent;
  }
}

const dismissedCookie = "lectory-install=dismissed";

function isAppleMobile() {
  return (
    /iPad|iPhone|iPod/.test(navigator.userAgent) ||
    (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1)
  );
}

export default function usePwaInstall() {
  const { t } = useTranslation();
  const { enqueueSnackbar } = useSnackbar();
  const theme = useTheme();
  const narrow = useMediaQuery(theme.breakpoints.down("sm"));
  const touch = useMediaQuery("(pointer: coarse)");
  const standalone = useMediaQuery("(display-mode: standalone)");
  const [candidate, setCandidate] = useState<InstallEvent | null>(null);
  const [dismissed, setDismissed] = useState(() =>
    document.cookie.split("; ").includes(dismissedCookie),
  );
  const dismiss = useCallback(() => {
    document.cookie = `${dismissedCookie}; Path=/; SameSite=Lax`;
    setDismissed(true);
  }, []);

  useEffect(() => {
    function capture(event: InstallEvent) {
      event.preventDefault();
      setCandidate(event);
    }
    window.addEventListener("beforeinstallprompt", capture);
    window.addEventListener("appinstalled", dismiss);
    return () => {
      window.removeEventListener("beforeinstallprompt", capture);
      window.removeEventListener("appinstalled", dismiss);
    };
  }, [dismiss]);

  const installed =
    standalone || ("standalone" in navigator && navigator.standalone === true);
  const eligible = narrow && touch && !installed && !dismissed;
  let method: "native" | "share" | null = null;
  if (eligible && candidate) {
    method = "native";
  } else if (eligible && isAppleMobile()) {
    method = "share";
  }

  function install() {
    if (candidate) {
      void candidate.prompt().catch(() => {
        enqueueSnackbar(t("pwa.installError"), { variant: "error" });
      });
      dismiss();
      setCandidate(null);
    }
  }

  return { method, dismiss, install };
}
