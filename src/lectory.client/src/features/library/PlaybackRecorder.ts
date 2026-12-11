import { type QueryClient } from "@tanstack/react-query";
import { ApiError } from "../../shared/apiRequest";
import { mergeWatched, watchedPercent } from "./watchedTimeline";
import {
  playbackKey,
  resetStudyQueries,
  updateProgress,
  writePlayback,
  type Playback,
  type PlaybackUpdate,
} from "./studyApi";

export class PlaybackRecorder {
  private current: Playback;
  private pending: PlaybackUpdate | null = null;
  private sending = false;
  private outdated = false;
  private lastSent = 0;
  private readonly client: QueryClient;
  private readonly user: string;
  private readonly lesson: string;
  private readonly course: string;
  private readonly token: string;
  private readonly onError: (error: Error | null) => void;
  private urgent = false;
  constructor(
    client: QueryClient,
    user: string,
    lesson: string,
    course: string,
    token: string,
    initial: Playback,
    onError: (error: Error | null) => void,
  ) {
    this.client = client;
    this.user = user;
    this.lesson = lesson;
    this.course = course;
    this.token = token;
    this.current = initial;
    this.onError = onError;
  }
  restore(video: HTMLMediaElement) {
    if (
      Number.isFinite(video.duration) &&
      this.current.positionMs > 0 &&
      this.current.positionMs < Math.round(video.duration * 1000) - 200
    ) {
      video.currentTime = this.current.positionMs / 1000;
    }
  }
  sample(video: HTMLMediaElement, immediate = false) {
    const active = this.client.getQueryData<Playback>(
      playbackKey(this.user, this.lesson),
    );
    if (
      this.outdated ||
      (active && active.videoKey !== this.current.videoKey)
    ) {
      return;
    }
    const duration = Math.round(video.duration * 1000);
    if (
      !Number.isSafeInteger(duration) ||
      duration <= 0 ||
      video.readyState === 0
    ) {
      return;
    }
    const position = Math.min(
      duration,
      Math.max(0, Math.round(video.currentTime * 1000)),
    );
    const watched = mergeWatched(this.current.watched, video.played, duration);
    if (
      position !== this.current.positionMs ||
      watched.length !== this.current.watched.length ||
      watched.some((v, i) => v !== this.current.watched[i])
    ) {
      const percent = Math.max(
        this.current.percent,
        watchedPercent(watched, duration),
      );
      this.current = {
        videoKey: this.current.videoKey,
        positionMs: position,
        watched,
        percent,
      };
      this.client.setQueryData(
        playbackKey(this.user, this.lesson),
        this.current,
      );
      updateProgress(this.client, this.user, {
        lessonId: this.lesson,
        lastStudiedAt: new Date().toISOString(),
        courseId: this.course,
        percent,
      });
      this.pending = {
        videoKey: this.current.videoKey,
        positionMs: position,
        durationMs: duration,
        watched: mergeWatched([], video.played, duration),
      };
    }
    if (immediate && this.sending && this.pending) {
      this.urgent = true;
    }
    if (immediate || Date.now() - this.lastSent >= 4000) {
      void this.flush();
    }
  }
  async flush() {
    if (this.outdated || this.sending || !this.pending) {
      return;
    }
    this.sending = true;
    this.urgent = false;
    this.lastSent = Date.now();
    const update = this.pending;
    this.pending = null;
    let success = false;
    try {
      await writePlayback(this.lesson, this.token, update);
      this.onError(null);
      success = true;
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        this.outdated = true;
        this.pending = null;
        void resetStudyQueries(this.client, this.user);
      } else if (error instanceof Error) {
        this.onError(error);
      }
      if (
        !this.outdated &&
        !(
          error instanceof ApiError &&
          (error.status === 404 || error.status === 403 || error.status === 401)
        )
      ) {
        this.pending ??= update;
      }
    } finally {
      this.sending = false;
    }
    if (success && this.urgent && this.pending) {
      void this.flush();
    }
  }
}
