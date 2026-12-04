import AutoStoriesOutlined from "@mui/icons-material/AutoStoriesOutlined";
import PlayCircleOutlined from "@mui/icons-material/PlayCircleOutlined";
import SearchOutlined from "@mui/icons-material/SearchOutlined";
import {
  Box,
  Card,
  CardActionArea,
  CardContent,
  InputAdornment,
  TextField,
  Typography,
} from "@mui/material";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

export function LibraryTiles({ children }: { children: ReactNode }) {
  return (
    <Box
      sx={{
        display: "grid",
        gridTemplateColumns: {
          xs: "1fr",
          sm: "repeat(2, minmax(0, 1fr))",
          md: "repeat(3, minmax(0, 1fr))",
          lg: "repeat(4, minmax(0, 1fr))",
        },
        gap: { xs: 2, md: 2.5 },
      }}
    >
      {children}
    </Box>
  );
}

export function LibraryTile({
  to,
  title,
  description,
  detail,
  authorName,
  coverUrl,
  kind,
}: {
  to: string;
  title: string;
  description: string | null;
  detail?: string;
  authorName?: string | null;
  coverUrl?: string;
  kind: "course" | "lesson";
}) {
  const ShelfIcon =
    kind === "course" ? AutoStoriesOutlined : PlayCircleOutlined;
  return (
    <Card
      variant="outlined"
      sx={{ "&:hover": { borderColor: "primary.main" } }}
    >
      <CardActionArea
        component={Link}
        to={to}
        sx={{
          height: "100%",
          display: "flex",
          flexDirection: "column",
          alignItems: "stretch",
          justifyContent: "flex-start",
        }}
      >
        <Box
          sx={{
            position: "relative",
            overflow: "hidden",
            aspectRatio: "2.35 / 1",
            minHeight: 96,
            display: "grid",
            placeItems: "center",
            bgcolor: "brand.main",
            color: kind === "course" ? "primary.main" : "secondary.main",
            "&::before, &::after": {
              content: '""',
              position: "absolute",
              width: "62%",
              aspectRatio: "1",
              border: 1,
              borderColor: "brand.ring",
              borderRadius: 4,
              transform: "rotate(-18deg)",
            },
            "&::before": { insetInlineStart: "-14%", top: "26%" },
            "&::after": { insetInlineEnd: "-19%", bottom: "28%" },
          }}
        >
          {coverUrl ? (
            <Box
              component="img"
              src={coverUrl}
              alt=""
              loading="lazy"
              sx={{
                position: "absolute",
                inset: 0,
                width: "100%",
                height: "100%",
                objectFit: "cover",
                zIndex: 1,
              }}
            />
          ) : (
            <ShelfIcon sx={{ fontSize: 44 }} />
          )}
        </Box>
        <CardContent sx={{ width: "100%", minWidth: 0, pb: 2 }}>
          <Typography
            component="h2"
            variant="h6"
            sx={{ overflowWrap: "anywhere" }}
          >
            {title}
          </Typography>
          {authorName && (
            <Typography variant="body2" sx={{ overflowWrap: "anywhere" }}>
              {authorName}
            </Typography>
          )}
          {detail && (
            <Typography variant="body2" color="text.secondary">
              {detail}
            </Typography>
          )}
          {description && (
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt: 0.75,
                display: "-webkit-box",
                WebkitBoxOrient: "vertical",
                WebkitLineClamp: 2,
                overflow: "hidden",
                overflowWrap: "anywhere",
              }}
            >
              {description}
            </Typography>
          )}
        </CardContent>
      </CardActionArea>
    </Card>
  );
}

export function LibrarySearch({
  label,
  value,
  onChange,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
}) {
  return (
    <TextField
      type="search"
      size="small"
      label={label}
      value={value}
      onChange={(event) => onChange(event.target.value)}
      sx={{
        width: { xs: "100%", sm: 260 },
        bgcolor: "background.paper",
        borderRadius: 1,
      }}
      slotProps={{
        input: {
          startAdornment: (
            <InputAdornment position="start">
              <SearchOutlined fontSize="small" />
            </InputAdornment>
          ),
        },
      }}
    />
  );
}
