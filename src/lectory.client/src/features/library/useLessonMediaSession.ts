import { useEffect, useRef } from "react";
import {
  courseCoverUrl,
  posterUrl,
  type Course,
  type Lesson,
} from "./libraryApi";

const artworkPlaceholder: MediaImage = {
  src: "/icons/lectory-512.png",
  sizes: "512x512",
  type: "image/png",
};
const mediaSessionHandoffMs = 1500;
let clearMetadataTimer: ReturnType<typeof setTimeout> | undefined;

export function useLessonMediaSession(lesson: Lesson, course?: Course) {
  const current = useRef<MediaMetadata | null>(null);
  const title = lesson.title;
  const album = lesson.categoryTitle;
  const artist = course?.authorName ?? "";
  const cover =
    (course && courseCoverUrl(course)) ??
    (lesson.coverVersion || !lesson.isAudio ? posterUrl(lesson) : undefined);

  useEffect(() => {
    if (!("mediaSession" in navigator) || typeof MediaMetadata !== "function") {
      return;
    }
    const session = navigator.mediaSession;
    clearTimeout(clearMetadataTimer);
    const source = cover ? new URL(cover, document.baseURI).href : undefined;
    const existingArtwork = session.metadata?.artwork.find(
      ({ src }) => src === source,
    );
    const metadata =
      current.current ??
      new MediaMetadata({
        title,
        artist,
        album,
        artwork: [existingArtwork ?? artworkPlaceholder],
      });
    current.current = metadata;
    if (metadata.title !== title) {
      metadata.title = title;
    }
    if (metadata.album !== album) {
      metadata.album = album;
    }
    if (metadata.artist !== artist) {
      metadata.artist = artist;
    }
    if (session.metadata !== metadata) {
      session.metadata = metadata;
    }

    const image = source && !existingArtwork ? new Image() : null;
    if (image && source) {
      image.onload = () => {
        if (session.metadata === metadata) {
          metadata.artwork = [
            {
              src: source,
              sizes: `${image.naturalWidth}x${image.naturalHeight}`,
            },
          ];
        }
      };
      image.src = source;
    }
    return () => {
      if (image) {
        image.onload = null;
      }
      if (session.metadata === metadata) {
        clearMetadataTimer = setTimeout(() => {
          if (session.metadata === metadata) {
            session.metadata = null;
          }
        }, mediaSessionHandoffMs);
      }
    };
  }, [title, album, artist, cover]);
}
