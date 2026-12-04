import StudyStatus from "./StudyStatus";
import AutoStoriesOutlined from "@mui/icons-material/AutoStoriesOutlined";
import SchoolOutlined from "@mui/icons-material/SchoolOutlined";
import SearchOutlined from "@mui/icons-material/SearchOutlined";
import {
  Box,
  Card,
  CardActionArea,
  CardContent,
  Divider,
  Stack,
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
        gridTemplateColumns: "repeat(auto-fit, minmax(min(100%, 16rem), 1fr))",
        "& > :only-child": { width: "100%", maxWidth: "35rem" },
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
  percent,
  authorName,
  coverUrl,
}: {
  to: string;
  title: string;
  description: string | null;
  detail?: string;
  percent?: number;
  authorName?: string | null;
  coverUrl?: string;
}) {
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
            maxHeight: 235,
            display: "grid",
            placeItems: "center",
            bgcolor: "brand.main",
            color: "primary.main",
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
          {percent === 100 && (
            <Box
              sx={{
                position: "absolute",
                insetBlockStart: 10,
                insetInlineEnd: 10,
                zIndex: 2,
                bgcolor: "background.paper",
                borderRadius: 5,
                px: 1.25,
                py: 0.6,
                boxShadow: 1,
              }}
            >
              <StudyStatus percent={100} />
            </Box>
          )}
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
            <AutoStoriesOutlined sx={{ fontSize: 44 }} />
          )}
        </Box>
        <CardContent sx={{ width: "100%", minWidth: 0, flex: 1 }}>
          <Typography
            component="h2"
            variant="h6"
            sx={{ overflowWrap: "anywhere" }}
          >
            <bdi>{title}</bdi>
          </Typography>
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
        <Divider />
        <Stack
          direction="row"
          useFlexGap
          spacing={1.5}
          sx={{
            alignItems: "center",
            justifyContent: "space-between",
            px: 2,
            py: 1.25,
            flexWrap: "wrap",
            color: "text.secondary",
          }}
        >
          {authorName && (
            <Stack
              direction="row"
              spacing={0.75}
              sx={{ alignItems: "center", minWidth: 0 }}
            >
              <SchoolOutlined fontSize="small" />
              <Typography variant="body2" sx={{ overflowWrap: "anywhere" }}>
                <bdi>{authorName}</bdi>
              </Typography>
            </Stack>
          )}
          <Stack
            spacing={0.25}
            sx={{ alignItems: "flex-end", marginInlineStart: "auto" }}
          >
            {percent !== undefined && percent < 100 && (
              <StudyStatus percent={percent} />
            )}
            <Typography variant="caption">{detail}</Typography>
          </Stack>
        </Stack>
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
