import BookmarkBorderRounded from "@mui/icons-material/BookmarkBorderRounded";
import BookmarkRounded from "@mui/icons-material/BookmarkRounded";
import { IconButton, Tooltip } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { favoritesKey, useCourseFavorites, writeFavorite } from "./favoriteApi";

export default function CourseFavoriteButton({
  userId,
  courseId,
  token,
}: {
  userId: string;
  courseId: string;
  token: string;
}) {
  const { t } = useTranslation();
  const client = useQueryClient();
  const favorites = useCourseFavorites(userId);
  const saved = favorites.data?.includes(courseId) ?? false;
  const unavailable = favorites.isError && !favorites.data;
  const toggle = useMutation({
    meta: { errorTitle: "library.catalog.favoriteSaveError" },
    mutationFn: (value: boolean) => writeFavorite(courseId, token, value),
    onSuccess: (_, value) => {
      const key = favoritesKey(userId);
      client.setQueryData<string[]>(key, (old) => {
        const ids = new Set(old);
        if (value) {
          ids.add(courseId);
        } else {
          ids.delete(courseId);
        }
        return [...ids];
      });
      return client.invalidateQueries({ queryKey: key });
    },
  });

  const label = unavailable
    ? t("common.retry")
    : t(
        saved
          ? "library.catalog.removeFavorite"
          : "library.catalog.addFavorite",
      );
  return (
    <Tooltip title={label} disableInteractive>
      <span>
        <IconButton
          size="small"
          color={saved ? "primary" : "default"}
          aria-label={label}
          aria-pressed={saved}
          loading={favorites.isPending || toggle.isPending}
          onClick={() => {
            if (unavailable) {
              void favorites.refetch();
            } else {
              toggle.mutate(!saved);
            }
          }}
        >
          {saved ? <BookmarkRounded /> : <BookmarkBorderRounded />}
        </IconButton>
      </span>
    </Tooltip>
  );
}
