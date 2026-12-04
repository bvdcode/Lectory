import AttachFileOutlinedIcon from "@mui/icons-material/AttachFileOutlined";
import DeleteOutlinedIcon from "@mui/icons-material/DeleteOutlined";
import {
  Alert,
  Button,
  IconButton,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { attachmentUrl, type LessonAttachment } from "./attachmentApi";

type Props = {
  lesson: string;
  files?: LessonAttachment[];
  error?: Error | null;
  retry: () => void;
  addAction?: React.ReactNode;
  onRemove?: (file: LessonAttachment) => void;
};

export default function LessonAttachments({
  lesson,
  files,
  error,
  retry,
  addAction,
  onRemove,
}: Props) {
  const { t } = useTranslation();
  if (!files?.length && !error && !addAction) {
    return null;
  }

  return (
    <Stack
      component="section"
      spacing={0.5}
      aria-label={t("library.attachments")}
    >
      <Stack
        direction="row"
        spacing={1}
        useFlexGap
        sx={{
          alignItems: "center",
          justifyContent: "space-between",
          flexWrap: "wrap",
        }}
      >
        <Typography variant="subtitle2" component="h2">
          {t("library.attachments")}
        </Typography>
        {addAction}
      </Stack>
      {error && (
        <Alert
          severity="error"
          action={
            <Button size="small" onClick={retry}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(error, t)}
        </Alert>
      )}
      {!!files?.length && (
        <List dense disablePadding>
          {files.map((file) => (
            <ListItem
              key={file.id}
              disablePadding
              secondaryAction={
                onRemove && (
                  <Tooltip title={t("library.deleteAttachment")}>
                    <IconButton
                      edge="end"
                      size="small"
                      aria-label={t("library.deleteAttachment")}
                      onClick={() => onRemove(file)}
                    >
                      <DeleteOutlinedIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                )
              }
            >
              <Tooltip title={file.name} describeChild>
                <ListItemButton
                  component="a"
                  href={attachmentUrl(lesson, file.id)}
                  download
                  disableGutters
                >
                  <ListItemIcon sx={{ minWidth: 28 }}>
                    <AttachFileOutlinedIcon fontSize="small" />
                  </ListItemIcon>
                  <ListItemText
                    primary={file.name}
                    slotProps={{
                      primary: { dir: "auto", noWrap: true },
                    }}
                  />
                </ListItemButton>
              </Tooltip>
            </ListItem>
          ))}
        </List>
      )}
    </Stack>
  );
}
