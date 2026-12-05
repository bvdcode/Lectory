import AttachFileOutlinedIcon from "@mui/icons-material/AttachFileOutlined";
import { Alert, Button, Stack } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { newGuid } from "../../shared/newGuid";
import {
  attachmentKey,
  uploadAttachment,
  useLessonAttachments,
  type LessonAttachment,
} from "./attachmentApi";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LessonAttachments from "./LessonAttachments";

type Upload = { id: string; file: File };

export default function LessonAttachmentEditor({
  user,
  lesson,
  token,
}: {
  user: string;
  lesson: string;
  token: string;
}) {
  const { t } = useTranslation();
  const input = useRef<HTMLInputElement>(null);
  const pending = useRef<Upload[]>([]);
  const client = useQueryClient();
  const files = useLessonAttachments(user, lesson);
  const [deleting, setDeleting] = useState<LessonAttachment>();
  const upload = useMutation({
    mutationFn: async (queue: Upload[]) => {
      pending.current = queue;
      for (const [index, { id, file }] of queue.entries()) {
        await uploadAttachment(lesson, id, token, file);
        pending.current = queue.slice(index + 1);
      }
    },
    onSettled: () =>
      client.invalidateQueries({ queryKey: attachmentKey(user, lesson) }),
  });
  return (
    <Stack spacing={1}>
      <LessonAttachments
        user={user}
        lesson={lesson}
        files={files.data}
        error={files.error}
        retry={() => void files.refetch()}
        onRemove={setDeleting}
        addAction={
          <Button
            size="small"
            startIcon={<AttachFileOutlinedIcon />}
            loading={upload.isPending}
            onClick={() => input.current?.click()}
          >
            {t("library.addAttachments")}
          </Button>
        }
      />
      <input
        hidden
        type="file"
        ref={input}
        multiple
        aria-label={t("library.addAttachments")}
        onChange={(event) => {
          const selected = Array.from(event.target.files ?? []);
          if (selected.length) {
            upload.mutate(selected.map((file) => ({ id: newGuid(), file })));
          }
          event.target.value = "";
        }}
      />
      {upload.error && (
        <Alert
          severity="error"
          action={
            <Button size="small" onClick={() => upload.mutate(pending.current)}>
              {t("common.retry")}
            </Button>
          }
        >
          {apiErrorMessage(upload.error, t)}
        </Alert>
      )}
      {deleting && (
        <DeleteLibraryItemDialog
          userId={user}
          requestToken={token}
          item={{ id: deleting.id, title: deleting.name }}
          collection="attachments"
          lessonId={lesson}
          onClose={() => setDeleting(undefined)}
          onDeleted={() => setDeleting(undefined)}
        />
      )}
    </Stack>
  );
}
