import TuneRounded from "@mui/icons-material/TuneRounded";
import {
  Autocomplete,
  Button,
  Chip,
  Popover,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useTheme } from "@mui/material/styles";
import { useId, useState, type RefObject } from "react";
import { useTranslation } from "react-i18next";
import { catalogFilterNames, type CatalogFilters } from "./courseCatalog";

export default function CatalogFilterBar({
  heading,
  filters,
  options,
  onChange,
}: {
  heading: RefObject<HTMLHeadingElement | null>;
  filters: CatalogFilters;
  options: Record<keyof CatalogFilters, string[]>;
  onChange: (value: CatalogFilters) => void;
}) {
  const { t } = useTranslation();
  const dialogId = useId();
  const edge = useTheme().direction === "rtl" ? "left" : "right";
  const [anchor, setAnchor] = useState<HTMLButtonElement | null>(null);
  const [draft, setDraft] = useState(filters);
  const active = catalogFilterNames.filter((name) => filters[name]);
  const available = catalogFilterNames.filter(
    (name) => options[name].length > 0 || filters[name],
  );
  const caption = t("library.catalog.filters");
  const close = () => setAnchor(null);

  return (
    <Stack spacing={1}>
      <Stack
        direction="row"
        sx={{ alignItems: "center", justifyContent: "space-between", gap: 1 }}
      >
        <Typography
          component="h1"
          variant="h5"
          ref={heading}
          sx={{ minWidth: 0, overflowWrap: "anywhere" }}
        >
          {t("library.catalog.all")}
        </Typography>
        {available.length > 0 && (
          <Button
            size="small"
            startIcon={<TuneRounded />}
            sx={{ flexShrink: 0, whiteSpace: "nowrap" }}
            aria-haspopup="dialog"
            aria-expanded={Boolean(anchor)}
            aria-controls={anchor ? dialogId : undefined}
            onClick={(event) => {
              setDraft(filters);
              setAnchor(event.currentTarget);
            }}
          >
            {caption}
          </Button>
        )}
      </Stack>
      {active.length > 0 && (
        <Stack
          direction="row"
          useFlexGap
          spacing={0.75}
          sx={{ flexWrap: "wrap" }}
        >
          {active.map((name) => (
            <Chip
              key={name}
              size="small"
              variant="outlined"
              label={<bdi>{filters[name]}</bdi>}
              title={filters[name]}
              onDelete={() => onChange({ ...filters, [name]: "" })}
              sx={{
                maxWidth: "100%",
                "& .MuiChip-deleteIcon": {
                  color: "text.secondary",
                  "&:hover": { color: "text.primary" },
                },
              }}
            />
          ))}
        </Stack>
      )}
      <Popover
        open={Boolean(anchor)}
        anchorEl={anchor}
        onClose={close}
        anchorOrigin={{ vertical: "bottom", horizontal: edge }}
        transformOrigin={{ vertical: "top", horizontal: edge }}
        slotProps={{
          paper: {
            id: dialogId,
            role: "dialog",
            "aria-label": caption,
            "aria-modal": true,
            sx: { width: 320 },
          },
        }}
      >
        <Stack spacing={1.5} sx={{ p: 2 }}>
          {available.map((name) => (
            <Autocomplete
              key={name}
              size="small"
              disablePortal
              options={options[name]}
              value={draft[name] || null}
              isOptionEqualToValue={(value, option) =>
                value.toLowerCase() === option.toLowerCase()
              }
              onChange={(_, value) =>
                setDraft({ ...draft, [name]: value ?? "" })
              }
              renderInput={(params) => (
                <TextField {...params} label={t(`library.catalog.${name}`)} />
              )}
            />
          ))}
          <Button
            size="small"
            variant="contained"
            sx={{ alignSelf: "flex-end" }}
            onClick={() => {
              close();
              onChange(draft);
            }}
          >
            {t("common.apply")}
          </Button>
        </Stack>
      </Popover>
    </Stack>
  );
}
