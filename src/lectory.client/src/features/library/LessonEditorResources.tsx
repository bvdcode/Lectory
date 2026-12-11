import LessonAttachmentEditor from "./LessonAttachmentEditor";
import LessonCoverEditor from "./LessonCoverEditor";
import LessonSubtitleEditor from "./LessonSubtitleEditor";
import type { Lesson } from "./libraryApi";

export default function LessonEditorResources({
  lesson,
  user,
  token,
  busy,
  replacingMedia,
}: {
  lesson: Lesson;
  user: string;
  token: string;
  busy: boolean;
  replacingMedia: boolean;
}) {
  return (
    <>
      {!lesson.isText && (
        <LessonCoverEditor
          lesson={lesson}
          user={user}
          token={token}
          disabled={busy}
        />
      )}
      <LessonAttachmentEditor user={user} lesson={lesson.id} token={token} />
      {lesson.videoPath && !lesson.isAudio && !replacingMedia && (
        <LessonSubtitleEditor user={user} lesson={lesson.id} token={token} />
      )}
    </>
  );
}
