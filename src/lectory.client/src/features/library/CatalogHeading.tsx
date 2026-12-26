import { Chip, Stack, Typography } from "@mui/material";
import type { Ref } from "react";
import { useTranslation } from "react-i18next";
import type { CatalogScope } from "./catalogLocation";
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
  scope,
  onChange,
  hideTitle,
}: {
  heading: Ref<HTMLHeadingElement>;
  query: string;
  filters: CatalogFilters;
  scope: CatalogScope;
  onChange: (query: string, filters: CatalogFilters) => void;
  hideTitle?: boolean;
}) {
  const { t } = useTranslation();
  const active = catalogFilterNames.filter((name) => filters[name]);
  const title = catalogHeading(scope, Boolean(query || active.length));
  const showTitle = !hideTitle;

  if (!showTitle && !query && active.length === 0) {
    return null;
  }

  return (
    <Stack
      direction="row"
      useFlexGap
      spacing={1}
      sx={{ alignItems: "center", flexWrap: "wrap" }}
    >
      {showTitle && (
        <Typography component="h1" variant="h5" ref={heading}>
          {t(title)}
        </Typography>
      )}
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

function catalogHeading(scope: CatalogScope, filtered: boolean) {
  switch (scope) {
    case "mine":
      return "profile.learning.myCourses";
    case "favorites":
      return "library.catalog.favorites";
    case "completed":
      return "profile.learning.completed";
    case "all":
      return filtered ? "library.catalog.results" : "library.catalog.all";
  }
}
