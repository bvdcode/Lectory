import { Chip, Stack, Typography } from "@mui/material";
import type { Ref } from "react";
import { useTranslation } from "react-i18next";
import { catalogFilterNames, type CatalogFilters } from "./courseCatalog";

const chipStyle = {
  maxWidth: "100%",
  "& .MuiChip-deleteIcon": {
    color: "text.secondary",
    "&:hover": { color: "text.primary" },
  },
} as const;

export default function CatalogHeading({
  heading,
  query,
  filters,
  favorites,
  onChange,
}: {
  heading: Ref<HTMLHeadingElement>;
  query: string;
  filters: CatalogFilters;
  favorites: boolean;
  onChange: (query: string, filters: CatalogFilters) => void;
}) {
  const { t } = useTranslation();
  const active = catalogFilterNames.filter((name) => filters[name]);
  const title = favorites
    ? "library.catalog.favorites"
    : query || active.length
      ? "library.catalog.results"
      : "library.catalog.all";

  return (
    <Stack
      direction="row"
      useFlexGap
      spacing={1}
      sx={{ alignItems: "center", flexWrap: "wrap" }}
    >
      <Typography component="h1" variant="h5" ref={heading}>
        {t(title)}
      </Typography>
      {query && (
        <Chip
          size="small"
          label={<bdi>{query}</bdi>}
          title={query}
          sx={chipStyle}
          onDelete={() => onChange("", filters)}
        />
      )}
      {active.map((name) => (
        <Chip
          key={name}
          size="small"
          variant="outlined"
          label={<bdi>{filters[name]}</bdi>}
          title={filters[name]}
          sx={chipStyle}
          onDelete={() => onChange(query, { ...filters, [name]: "" })}
        />
      ))}
    </Stack>
  );
}
