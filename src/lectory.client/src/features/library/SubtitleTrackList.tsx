import DeleteOutlineRounded from "@mui/icons-material/DeleteOutlineRounded";
import FileUploadOutlined from "@mui/icons-material/FileUploadOutlined";
import { IconButton, List, ListItem, ListItemText, Stack } from "@mui/material";
import { useTranslation } from "react-i18next";
import { labelSubtitleTracks } from "./subtitleLabels";
import type { SubtitleTrack } from "./subtitleApi";

export default function SubtitleTrackList({
  tracks,
  disabled,
  onReplace,
  onDelete,
}: {
  tracks: SubtitleTrack[];
  disabled: boolean;
  onReplace: (track: SubtitleTrack) => void;
  onDelete: (track: SubtitleTrack) => void;
}) {
  const { t, i18n } = useTranslation();
  const labels = labelSubtitleTracks(
    tracks,
    i18n.resolvedLanguage ?? i18n.language,
  );
  const replace = t("library.subtitles.replaceTrack");
  const remove = t("library.subtitles.deleteTrack");
  return (
    <List dense disablePadding>
      {labels.map((track) => (
        <ListItem
          key={`${track.language}/${track.fingerprint}`}
          disableGutters
          sx={{ gap: 1 }}
        >
          <ListItemText
            primary={track.name}
            secondary={track.label}
            sx={{ minWidth: 0 }}
            slotProps={{ primary: { noWrap: true, title: track.name } }}
          />
          <Stack direction="row" spacing={0.5} sx={{ flexShrink: 0 }}>
            <IconButton
              aria-label={`${replace} · ${track.name}`}
              title={replace}
              disabled={disabled}
              onClick={() => onReplace(track)}
            >
              <FileUploadOutlined fontSize="small" />
            </IconButton>
            <IconButton
              aria-label={`${remove} · ${track.name}`}
              title={remove}
              disabled={disabled}
              onClick={() => onDelete(track)}
            >
              <DeleteOutlineRounded fontSize="small" />
            </IconButton>
          </Stack>
        </ListItem>
      ))}
    </List>
  );
}
