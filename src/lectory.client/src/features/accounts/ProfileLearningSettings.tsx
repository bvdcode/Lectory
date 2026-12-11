import EmojiEventsOutlined from "@mui/icons-material/EmojiEventsOutlined";
import RestartAltRounded from "@mui/icons-material/RestartAltRounded";
import VisibilityOffOutlined from "@mui/icons-material/VisibilityOffOutlined";
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Stack,
  Typography,
} from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useSnackbar } from "notistack";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { resetStudyQueries } from "../library/studyApi";
import { completedPath } from "../library/catalogLocation";
import { changeAccount, sessionKey } from "./accountsApi";

const actions = {
  progress: {
    url: "/api/library/progress",
    label: "profile.learning.resetProgress",
    confirm: "profile.learning.confirmProgress",
    done: "profile.learning.progressReset",
  },
  content: {
    url: "/api/auth/preferences/sensitive-courses",
    label: "profile.learning.resetContent",
    confirm: "profile.learning.confirmContent",
    done: "profile.learning.contentReset",
  },
} as const;

type Reset = keyof typeof actions;

export default function ProfileLearningSettings({
  userId,
  token,
}: {
  userId: string;
  token: string;
}) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const { enqueueSnackbar } = useSnackbar();
  const sectionId = useId();
  const titleId = useId();
  const [selected, setSelected] = useState<Reset | null>(null);
  const reset = useMutation({
    mutationFn: (type: Reset) =>
      changeAccount(actions[type].url, token, "DELETE"),
    onSuccess: async (_, type) => {
      switch (type) {
        case "progress":
          await resetStudyQueries(queryClient, userId);
          break;
        case "content":
          await queryClient.invalidateQueries({
            queryKey: sessionKey,
            exact: true,
          });
          break;
      }
      setSelected(null);
      enqueueSnackbar(t(actions[type].done), { variant: "success" });
    },
  });
  function select(action: Reset | null) {
    reset.reset();
    setSelected(action);
  }
  return (
    <Stack spacing={1.5} component="section" aria-labelledby={sectionId}>
      <Typography component="h2" variant="h6" id={sectionId}>
        {t("profile.learning.heading")}
      </Typography>
      <List
        disablePadding
        sx={{
          "& .MuiListItemButton-root": { px: 1, minHeight: 44 },
          "& .MuiListItemIcon-root": { minWidth: 36 },
        }}
      >
        <ListItemButton component={Link} to={completedPath}>
          <ListItemIcon>
            <EmojiEventsOutlined fontSize="small" />
          </ListItemIcon>
          <ListItemText primary={t("profile.learning.completed")} />
        </ListItemButton>
        <ListItemButton onClick={() => select("progress")}>
          <ListItemIcon>
            <RestartAltRounded fontSize="small" />
          </ListItemIcon>
          <ListItemText primary={t(actions.progress.label)} />
        </ListItemButton>
        <ListItemButton onClick={() => select("content")}>
          <ListItemIcon>
            <VisibilityOffOutlined fontSize="small" />
          </ListItemIcon>
          <ListItemText primary={t(actions.content.label)} />
        </ListItemButton>
      </List>
      {selected && (
        <Dialog
          open
          fullWidth
          maxWidth="xs"
          aria-labelledby={titleId}
          onClose={reset.isPending ? undefined : () => select(null)}
        >
          <DialogTitle id={titleId}>{t(actions[selected].label)}</DialogTitle>
          <DialogContent>
            <Stack spacing={1.5}>
              <DialogContentText>
                {t(actions[selected].confirm)}
              </DialogContentText>
              {reset.isError && (
                <Alert severity="error">
                  {apiErrorMessage(reset.error, t)}
                </Alert>
              )}
            </Stack>
          </DialogContent>
          <DialogActions>
            <Button
              autoFocus
              disabled={reset.isPending}
              onClick={() => select(null)}
            >
              {t("common.cancel")}
            </Button>
            <Button
              color={selected === "progress" ? "error" : "primary"}
              loading={reset.isPending}
              onClick={() => reset.mutate(selected)}
            >
              {t("profile.learning.reset")}
            </Button>
          </DialogActions>
        </Dialog>
      )}
    </Stack>
  );
}
