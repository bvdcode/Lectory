import {
  Alert,
  Autocomplete,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import PageProgress from "../../shared/PageProgress";
import {
  catalogFilterNames,
  catalogFilterOptions,
  type CatalogFilters,
} from "./courseCatalog";
import { catalogKey, readCatalog } from "./libraryApi";

export default function CatalogFiltersDialog({
  userId,
  filters,
  onApply,
  onClose,
}: {
  userId: string;
  filters: CatalogFilters;
  onApply: (filters: CatalogFilters) => void;
  onClose: () => void;
}) {
  const { t, i18n } = useTranslation();
  const titleId = useId();
  const [draft, setDraft] = useState(filters);
  const catalog = useQuery({
    queryKey: catalogKey(userId),
    queryFn: ({ signal }) => readCatalog(signal),
  });
  const options = catalogFilterOptions(catalog.data ?? [], i18n.language);
  const available = catalogFilterNames.filter(
    (name) => options[name].length > 0 || filters[name],
  );

  return (
    <Dialog
      open
      fullWidth
      maxWidth="xs"
      aria-labelledby={titleId}
      onClose={onClose}
    >
      <DialogTitle id={titleId}>{t("library.catalog.filters")}</DialogTitle>
      <DialogContent dividers>
        {catalog.isError ? (
          <Alert
            severity="error"
            action={
              <Button onClick={() => void catalog.refetch()}>
                {t("common.retry")}
              </Button>
            }
          >
            {apiErrorMessage(catalog.error, t)}
          </Alert>
        ) : catalog.isPending ? (
          <PageProgress />
        ) : !available.length ? (
          <Typography color="text.secondary">
            {t("library.catalog.noFilters")}
          </Typography>
        ) : (
          <Stack spacing={1.5}>
            {available.map((name) => (
              <Autocomplete
                key={name}
                size="small"
                options={options[name]}
                value={draft[name] || null}
                isOptionEqualToValue={(value, option) =>
                  value.toLowerCase() === option.toLowerCase()
                }
                noOptionsText={t("library.noResults")}
                onChange={(_, value) =>
                  setDraft({ ...draft, [name]: value ?? "" })
                }
                renderInput={(params) => (
                  <TextField {...params} label={t(`library.catalog.${name}`)} />
                )}
                slotProps={{ listbox: { sx: { maxHeight: 224 } } }}
              />
            ))}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{t("common.cancel")}</Button>
        <Button
          variant="contained"
          disabled={!available.length}
          onClick={() => onApply(draft)}
        >
          {t("common.apply")}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
