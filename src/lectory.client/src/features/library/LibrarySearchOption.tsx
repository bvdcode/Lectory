import { Stack, Typography } from "@mui/material";
import type { LibrarySearchHit } from "./libraryApi";

export default function LibrarySearchOption({
  hit,
}: {
  hit: LibrarySearchHit;
}) {
  return (
    <Stack sx={{ minWidth: 0 }}>
      <Typography variant="body2" noWrap dir="auto">
        {hit.title}
      </Typography>
      {Object.entries({ context: hit.context, match: hit.match }).map(
        ([key, value]) =>
          value && (
            <Typography
              key={key}
              variant="caption"
              color="text.secondary"
              noWrap
              dir="auto"
            >
              {value}
            </Typography>
          ),
      )}
    </Stack>
  );
}
