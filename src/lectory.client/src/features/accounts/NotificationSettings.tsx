import CheckCircleOutlined from "@mui/icons-material/CheckCircleOutlined";
import { Stack, Typography } from "@mui/material";
import { useTranslation } from "react-i18next";
import type { PushPermission } from "./useAccountPush";

const notificationStatus = {
  default: "profile.pushUndecided",
  denied: "profile.pushDenied",
  granted: "profile.pushGranted",
  unsupported: "profile.pushUnsupported",
} as const;

export default function NotificationSettings({
  pushPermission,
}: {
  pushPermission: PushPermission;
}) {
  const { t } = useTranslation();

  return (
    <Stack
      direction={{ xs: "column", sm: "row" }}
      sx={{ justifyContent: "space-between", gap: { xs: 0.5, sm: 1.5 } }}
    >
      <Typography>{t("profile.deviceNotifications")}</Typography>
      <Stack direction="row" sx={{ alignItems: "center", gap: 0.75 }}>
        <Typography
          color={
            pushPermission === "granted" ? "text.primary" : "text.secondary"
          }
        >
          {t(notificationStatus[pushPermission])}
        </Typography>
        {pushPermission === "granted" && (
          <CheckCircleOutlined color="success" fontSize="small" />
        )}
      </Stack>
    </Stack>
  );
}
