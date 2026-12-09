import { FormControlLabel, Switch } from "@mui/material";
import { useTranslation } from "react-i18next";

export default function ContentWarningSwitch({
  checked,
  disabled,
  onChange,
}: {
  checked: boolean;
  disabled: boolean;
  onChange: (checked: boolean) => void;
}) {
  const { t } = useTranslation();
  return (
    <FormControlLabel
      control={
        <Switch
          checked={checked}
          onChange={(_, next) => onChange(next)}
          disabled={disabled}
        />
      }
      label={t("library.contentWarning.setting")}
    />
  );
}
