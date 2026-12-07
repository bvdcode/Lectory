import { Box, Chip, Menu, MenuItem, Stack } from "@mui/material";
import { useId, useLayoutEffect, useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { libraryPath } from "./libraryRoutes";

const emptyTags: string[] = [];
const rowProps = {
  direction: "row",
  spacing: 0.75,
  useFlexGap: true,
} as const;
const tagStyle = { flexShrink: 0, maxWidth: "100%" } as const;
const filterPath = (name: "tag" | "category", value: string) =>
  libraryPath + "?" + new URLSearchParams({ [name]: value });

export default function CourseTags({
  category,
  tags: courseTags,
}: {
  category: string | null;
  tags: string[] | null;
}) {
  const { t } = useTranslation();
  const tags = courseTags ?? emptyTags;
  const categoryStyle = tags.length
    ? { ...tagStyle, maxWidth: "50%" }
    : tagStyle;
  const [visible, setVisible] = useState(0);
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const tagSizes = useRef<HTMLDivElement>(null);
  const moreSizes = useRef<HTMLDivElement>(null);
  const buttonId = useId();
  const menuId = useId();
  const more = useMemo(
    () =>
      Array.from({ length: tags.length }, (_, i) =>
        t("library.moreTags", { count: i + 1 }),
      ),
    [tags.length, t],
  );

  useLayoutEffect(() => {
    const measured = tagSizes.current;
    const counters = moreSizes.current;
    if (!measured || !counters) {
      return;
    }
    const chips = Array.from(measured.children);
    const badges = Array.from(counters.children);
    const categoryChip = category ? chips.shift() : undefined;

    const fit = () => {
      const available = measured.getBoundingClientRect().width;
      const gap = parseFloat(getComputedStyle(measured).columnGap) || 0;
      let used = categoryChip?.getBoundingClientRect().width ?? 0;
      let count = 0;
      for (const [index, chip] of chips.entries()) {
        used +=
          chip.getBoundingClientRect().width +
          (categoryChip || index ? gap : 0);
        const badge = badges[chips.length - index - 2];
        const reserved = badge ? badge.getBoundingClientRect().width + gap : 0;
        if (used + reserved <= available) {
          count = index + 1;
        }
      }
      setVisible(count);
      if (count === chips.length) {
        setAnchor(null);
      }
    };

    fit();
    const observer = new ResizeObserver(fit);
    observer.observe(measured);
    for (const chip of [...measured.children, ...badges]) {
      observer.observe(chip);
    }
    return () => observer.disconnect();
  }, [category, more, tags]);

  if (!category && !tags.length) {
    return null;
  }

  const hidden = tags.slice(visible);
  return (
    <Box sx={{ position: "relative", minWidth: 0 }}>
      <Stack {...rowProps}>
        {category && (
          <Chip
            component={Link}
            clickable
            size="small"
            label={<bdi>{category}</bdi>}
            to={filterPath("category", category)}
            sx={categoryStyle}
          />
        )}
        {tags.slice(0, visible).map((tag) => (
          <Chip
            key={tag}
            component={Link}
            clickable
            size="small"
            variant="outlined"
            label={<bdi>{tag}</bdi>}
            to={filterPath("tag", tag)}
            sx={tagStyle}
          />
        ))}
        {hidden.length > 0 && (
          <Chip
            id={buttonId}
            clickable
            size="small"
            variant="outlined"
            label={more[hidden.length - 1]}
            aria-haspopup="menu"
            aria-expanded={Boolean(anchor)}
            aria-controls={anchor ? menuId : undefined}
            onClick={(event) => setAnchor(event.currentTarget)}
            sx={{ minWidth: 0 }}
          />
        )}
      </Stack>
      {tags.length > 0 && (
        <Box
          aria-hidden="true"
          sx={{
            position: "absolute",
            insetInline: 0,
            top: 0,
            height: 0,
            overflow: "hidden",
            visibility: "hidden",
          }}
        >
          <Stack {...rowProps} ref={tagSizes}>
            {category && (
              <Chip
                size="small"
                label={<bdi>{category}</bdi>}
                sx={categoryStyle}
              />
            )}
            {tags.map((tag) => (
              <Chip
                key={tag}
                size="small"
                variant="outlined"
                label={<bdi>{tag}</bdi>}
                sx={tagStyle}
              />
            ))}
          </Stack>
          <Stack {...rowProps} ref={moreSizes}>
            {more.map((label, index) => (
              <Chip
                key={index}
                size="small"
                variant="outlined"
                label={label}
                sx={tagStyle}
              />
            ))}
          </Stack>
        </Box>
      )}
      <Menu
        anchorEl={anchor}
        open={Boolean(anchor) && hidden.length > 0}
        onClose={() => setAnchor(null)}
        slotProps={{ list: { id: menuId, "aria-labelledby": buttonId } }}
      >
        {hidden.map((tag) => (
          <MenuItem
            key={tag}
            component={Link}
            to={filterPath("tag", tag)}
            onClick={() => setAnchor(null)}
            sx={{ whiteSpace: "normal", overflowWrap: "anywhere" }}
          >
            <bdi>{tag}</bdi>
          </MenuItem>
        ))}
      </Menu>
    </Box>
  );
}
