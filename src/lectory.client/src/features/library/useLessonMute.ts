import type { SyntheticEvent } from "react";
import { useUserPreferences } from "../accounts/userPreferences";

export function useLessonMute() {
  const { preferences, changePreference } = useUserPreferences();
  const muted = preferences.playbackMuted === "true";

  function onVolumeChange({ currentTarget }: SyntheticEvent<HTMLMediaElement>) {
    if (currentTarget.muted !== muted) {
      void changePreference({
        key: "playbackMuted",
        value: currentTarget.muted ? "true" : "false",
      });
    }
  }

  return { muted, onVolumeChange };
}
