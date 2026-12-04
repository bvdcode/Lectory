import ArrowBackRounded from "@mui/icons-material/ArrowBackRounded";
import ArrowForwardRounded from "@mui/icons-material/ArrowForwardRounded";
import {
  Box,
  Breadcrumbs,
  Link,
  Typography,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { useTranslation } from "react-i18next";
import { Link as RouterLink } from "react-router-dom";
import { coursePath, libraryPath } from "./libraryRoutes";

export default function LibraryBreadcrumbs({
  current,
  category,
}: {
  current: string;
  category?: { id: string; title: string };
}) {
  const { t } = useTranslation();
  const theme = useTheme();
  const compact = useMediaQuery(theme.breakpoints.down("sm"));
  const library = t("library.heading");
  const navigation = t("library.navigation");

  if (compact) {
    const parent = category?.title ?? library;
    const BackIcon =
      theme.direction === "rtl" ? ArrowForwardRounded : ArrowBackRounded;
    return (
      <Box component="nav" aria-label={navigation}>
        <Link
          component={RouterLink}
          to={category ? coursePath(category.id) : libraryPath}
          underline="hover"
          color="text.secondary"
          variant="body2"
          title={parent}
          sx={{
            display: "inline-flex",
            alignItems: "center",
            maxWidth: "100%",
            minHeight: 32,
            gap: 0.75,
            verticalAlign: "middle",
          }}
        >
          <BackIcon sx={{ fontSize: "1rem" }} />
          <Typography component="span" variant="inherit" noWrap dir="auto">
            {parent}
          </Typography>
        </Link>
      </Box>
    );
  }

  return (
    <Breadcrumbs
      aria-label={navigation}
      sx={{
        "& ol": { flexWrap: "nowrap" },
        "& .MuiBreadcrumbs-li": { minWidth: 0 },
        "& .MuiBreadcrumbs-li:first-of-type": { flexShrink: 0 },
      }}
    >
      <Link component={RouterLink} to={libraryPath} underline="hover">
        {library}
      </Link>
      {category && (
        <Link
          component={RouterLink}
          to={coursePath(category.id)}
          title={category.title}
          dir="auto"
          noWrap
          sx={{ display: "block" }}
          underline="hover"
        >
          {category.title}
        </Link>
      )}
      <Typography
        variant="body2"
        aria-current="page"
        color="text.secondary"
        title={current}
        dir="auto"
        noWrap
      >
        {current}
      </Typography>
    </Breadcrumbs>
  );
}
