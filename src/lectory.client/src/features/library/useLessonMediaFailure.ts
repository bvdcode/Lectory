import { useEffect, useState, type RefObject } from "react";
import { ApiError, fetchApi } from "../../shared/apiRequest";

export type PlaybackFailure = {
  browserCode: number;
  requestError: ApiError | null;
  retryable: boolean;
};

export function useLessonMediaFailure(
  url: string,
  media: RefObject<HTMLMediaElement | null>,
) {
  const [failure, setFailure] = useState<PlaybackFailure | null>(null);

  useEffect(() => {
    const element = media.current;
    if (!element) {
      return;
    }
    let checking: AbortController | undefined;
    let lastError: MediaError | null = null;

    function cancelCheck() {
      const pending = checking;
      checking = undefined;
      pending?.abort();
    }

    async function diagnose(error: MediaError) {
      cancelCheck();
      const request = new AbortController();
      checking = request;
      const timeout = window.setTimeout(() => request.abort(), 6000);
      let requestError: ApiError | null = null;
      try {
        const response = await fetchApi(url, {
          cache: "no-store",
          headers: { Range: "bytes=0-0" },
          signal: request.signal,
        });
        await response.body?.cancel();
      } catch (error) {
        requestError = error instanceof ApiError ? error : new ApiError(null);
      } finally {
        window.clearTimeout(timeout);
      }
      if (checking !== request) {
        return;
      }
      checking = undefined;
      let retryable = error.code === MediaError.MEDIA_ERR_NETWORK;
      if (requestError) {
        const { status } = requestError;
        retryable =
          status === null || status === 408 || status === 429 || status >= 500;
      }
      setFailure({ browserCode: error.code, requestError, retryable });
    }

    function onError() {
      const error = element?.error;
      if (
        error &&
        error !== lastError &&
        error.code !== MediaError.MEDIA_ERR_ABORTED
      ) {
        lastError = error;
        void diagnose(error);
      }
    }
    function onCanPlay() {
      lastError = null;
      cancelCheck();
      setFailure(null);
    }

    element.addEventListener("error", onError);
    element.addEventListener("canplay", onCanPlay);
    const initialCheck = window.setTimeout(onError, 0);
    return () => {
      window.clearTimeout(initialCheck);
      element.removeEventListener("error", onError);
      element.removeEventListener("canplay", onCanPlay);
      cancelCheck();
    };
  }, [media, url]);

  function retry() {
    setFailure(null);
    media.current?.load();
  }

  return { failure, retry };
}
