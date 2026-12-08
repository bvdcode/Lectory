import { useMediaQuery, useTheme } from "@mui/material";

export function useCatalogColumns() {
  const { breakpoints } = useTheme();
  const tablet = useMediaQuery(breakpoints.up("sm"));
  const desktop = useMediaQuery(breakpoints.up("md"));
  const wide = useMediaQuery(breakpoints.up("lg"));
  return wide ? 4 : desktop ? 3 : tablet ? 2 : 1;
}
