import {
  Button,
  Drawer,
  Stack,
  Typography,
  useMediaQuery,
} from "@mui/material";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";

export default function AppInstallPrompt({
  open,
  method,
  dismiss,
  install,
}: {
  open: boolean;
  method: "native" | "share" | null;
  dismiss: () => void;
  install: () => void;
}) {
  const { t } = useTranslation();
  const titleId = useId();
  const descriptionId = useId();
  const reducedMotion = useMediaQuery("(prefers-reduced-motion: reduce)");
  const [instructions, setInstructions] = useState(false);

  function close() {
    setInstructions(false);
    dismiss();
  }

  return (
    <Drawer
      anchor="bottom"
      open={open}
      onClose={close}
      elevation={0}
      transitionDuration={reducedMotion ? 0 : undefined}
      slotProps={{
        paper: {
          role: "dialog",
          "aria-labelledby": titleId,
          "aria-describedby": descriptionId,
          sx: (theme) => ({
            borderTopLeftRadius: 2,
            borderTopRightRadius: 2,
            px: 3,
            pt: 2.5,
            pb: `calc(${theme.spacing(2)} + env(safe-area-inset-bottom, 0px))`,
          }),
        },
      }}
    >
      <Stack spacing={1}>
        <Typography id={titleId} variant="h6">
          {t("pwa.installTitle")}
        </Typography>
        <Typography
          id={descriptionId}
          variant="body2"
          color="text.secondary"
          aria-live="polite"
        >
          {t(
            instructions ? "pwa.installInstructions" : "pwa.installDescription",
          )}
        </Typography>
      </Stack>
      <Stack
        direction="row"
        useFlexGap
        spacing={1}
        sx={{ justifyContent: "flex-end", flexWrap: "wrap", mt: 2 }}
      >
        {instructions ? (
          <Button key="close" variant="contained" onClick={close}>
            {t("common.close")}
          </Button>
        ) : (
          <>
            <Button onClick={close}>{t("pwa.installLater")}</Button>
            <Button
              variant="contained"
              onClick={() => {
                if (method === "share") {
                  setInstructions(true);
                } else {
                  install();
                }
              }}
            >
              {t("pwa.install")}
            </Button>
          </>
        )}
      </Stack>
    </Drawer>
  );
}
