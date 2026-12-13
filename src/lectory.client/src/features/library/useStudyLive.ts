import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect } from "react";
import { sessionKey } from "../accounts/accountsApi";
import { whisperHistoryKey } from "../accounts/whisperHistoryQuery";
import { libraryQueryKey } from "./libraryApi";
import {
  notesKey,
  resetStudyQueries,
  updateProgress,
  type LessonProgress,
} from "./studyApi";

export function useStudyLive(userId: string) {
  const client = useQueryClient();
  useEffect(() => {
    const hub = new HubConnectionBuilder()
      .withUrl("/api/library/live")
      .configureLogging(LogLevel.None)
      .withAutomaticReconnect()
      .build();
    let closed = false;
    let retry: ReturnType<typeof setTimeout>;
    function refresh() {
      void client.invalidateQueries({ queryKey: libraryQueryKey(userId) });
      void client.invalidateQueries({ queryKey: whisperHistoryKey });
    }
    function start() {
      if (closed) {
        return;
      }
      void hub
        .start()
        .then(() => {
          if (!closed) {
            refresh();
          }
        })
        .catch(() => {
          if (!closed) {
            clearTimeout(retry);
            retry = setTimeout(start, 5000);
          }
        });
    }
    hub.on("ProgressChanged", (progress: LessonProgress) => {
      if (!closed) {
        updateProgress(client, userId, progress);
      }
    });
    hub.on("NotesChanged", (lessonId: string) => {
      if (!closed) {
        void client.invalidateQueries({ queryKey: notesKey(userId, lessonId) });
      }
    });
    hub.on("ProgressReset", () => {
      if (!closed) {
        void resetStudyQueries(client, userId);
      }
    });
    hub.on("ContentConfirmationsReset", () => {
      if (!closed) {
        void client.invalidateQueries({ queryKey: sessionKey, exact: true });
      }
    });
    hub.on("WhisperLogChanged", () => {
      if (!closed) {
        void client.invalidateQueries({ queryKey: whisperHistoryKey });
      }
    });
    hub.onreconnected(refresh);
    hub.onclose(() => {
      if (!closed) {
        clearTimeout(retry);
        retry = setTimeout(start, 5000);
      }
    });
    start();
    return () => {
      closed = true;
      clearTimeout(retry);
      void hub.stop();
    };
  }, [client, userId]);
}
