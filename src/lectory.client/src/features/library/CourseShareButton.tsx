import ShareOutlined from "@mui/icons-material/ShareOutlined";
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  IconButton,
  LinearProgress,
  Tooltip,
} from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import CourseImportLinkField from "./CourseImportLinkField";
import { createCourseImportLink } from "./courseTransferApi";
import type { Course } from "./libraryApi";

export default function CourseShareButton({
  course,
  token,
}: {
  course: Pick<Course, "id" | "title">;
  token: string;
}) {
  const { t } = useTranslation();
  const title = useId();
  const [open, setOpen] = useState(false);
  const link = useMutation({
    mutationFn: () => createCourseImportLink(course.id, token),
  });
  const label = t("library.transfer.generate");

  return (
    <>
      <Tooltip title={label} disableInteractive>
        <IconButton
          size="small"
          aria-label={label}
          aria-haspopup="dialog"
          onClick={() => {
            link.mutate();
            setOpen(true);
          }}
        >
          <ShareOutlined fontSize="small" />
        </IconButton>
      </Tooltip>
      <Dialog
        open={open}
        onClose={() => setOpen(false)}
        aria-labelledby={title}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle id={title} sx={{ overflowWrap: "anywhere" }}>
          <bdi>{course.title}</bdi>
        </DialogTitle>
        <DialogContent dividers>
          {link.isPending && (
            <LinearProgress aria-label={t("common.loading")} />
          )}
          {link.data && <CourseImportLinkField url={link.data.url} />}
          {link.error && (
            <Alert
              severity="error"
              action={
                <Button size="small" onClick={() => link.mutate()}>
                  {t("common.retry")}
                </Button>
              }
            >
              {apiErrorMessage(link.error, t)}
            </Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>{t("common.close")}</Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
