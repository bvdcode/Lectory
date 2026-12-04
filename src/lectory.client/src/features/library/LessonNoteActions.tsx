import MoreHorizRounded from "@mui/icons-material/MoreHorizRounded";
import { IconButton, Menu, MenuItem } from "@mui/material";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { noteActionPosition } from "./libraryEditAction";

export default function LessonNoteActions({
  disabled,
  onCancel,
  onDelete,
}: {
  disabled: boolean;
  onCancel: () => void;
  onDelete: () => void;
}) {
  const { t } = useTranslation();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [confirming, setConfirming] = useState(false);

  function close() {
    setAnchor(null);
    setConfirming(false);
  }

  return (
    <>
      <IconButton
        size="small"
        aria-label={t("study.editNote")}
        sx={noteActionPosition}
        aria-haspopup="menu"
        aria-expanded={Boolean(anchor)}
        disabled={disabled}
        onClick={(event) => setAnchor(event.currentTarget)}
      >
        <MoreHorizRounded fontSize="small" />
      </IconButton>
      <Menu
        disablePortal
        anchorEl={anchor}
        open={Boolean(anchor)}
        onClose={close}
      >
        <MenuItem onClick={onCancel}>{t("common.cancel")}</MenuItem>
        <MenuItem
          onClick={() => {
            if (confirming) {
              close();
              onDelete();
            } else {
              setConfirming(true);
            }
          }}
          sx={{ color: "error.main" }}
        >
          {t(confirming ? "study.confirmDeleteNote" : "study.deleteNote")}
        </MenuItem>
      </Menu>
    </>
  );
}
