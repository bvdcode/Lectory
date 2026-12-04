import ListAltOutlined from "@mui/icons-material/ListAltOutlined";
import ExpandMoreRounded from "@mui/icons-material/ExpandMoreRounded";
import {
  Box,
  Button,
  Menu,
  MenuItem,
  Typography,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { useEffect, useId, useLayoutEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";

type OutlineEntry = { id: string; title: string };

export default function CourseOutline({
  entries,
}: {
  entries: OutlineEntry[];
}) {
  const { t } = useTranslation();
  const menuId = useId();
  const buttonId = useId();
  const trigger = useRef<HTMLButtonElement>(null);
  const target = useRef<string | null>(null);
  const measuredWidth = useRef<number | undefined>(undefined);
  const widthAnimation = useRef<Animation | null>(null);
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [active, setActive] = useState<string>();
  const reducedMotion = useMediaQuery("(prefers-reduced-motion: reduce)");
  const { transitions } = useTheme();

  useEffect(() => {
    const surface = trigger.current?.closest<HTMLElement>(
      "[data-library-scroll-surface]",
    );
    const sections = entries.flatMap(({ id }) => {
      const section = document.getElementById(id);
      return section ? [section] : [];
    });
    if (!surface || sections.length === 0) {
      return;
    }

    const reversedSections = sections.slice().reverse();
    let frame = 0;
    function track() {
      if (!surface) {
        return;
      }
      const first = sections[0];
      const margin =
        parseFloat(getComputedStyle(first).scrollMarginBlockStart) || 0;
      const line = surface.getBoundingClientRect().top + margin + 1;
      const atEnd =
        surface.scrollTop > 0 &&
        surface.scrollTop + surface.clientHeight >= surface.scrollHeight - 1;
      const current = atEnd
        ? reversedSections[0]
        : reversedSections.find(
            (section) => section.getBoundingClientRect().top <= line,
          );
      setActive(current?.id);
    }
    function schedule() {
      cancelAnimationFrame(frame);
      frame = requestAnimationFrame(track);
    }

    const observer = new ResizeObserver(schedule);
    observer.observe(surface);
    for (const section of sections) {
      observer.observe(section);
    }
    surface.addEventListener("scroll", schedule, { passive: true });
    schedule();
    return () => {
      cancelAnimationFrame(frame);
      observer.disconnect();
      surface.removeEventListener("scroll", schedule);
    };
  }, [entries]);

  const label = t("library.courseContents");
  const current = entries.find(({ id }) => id === active);

  useLayoutEffect(() => {
    const button = trigger.current;
    if (!button) {
      return;
    }

    const observer = new ResizeObserver(() => {
      measuredWidth.current = button.getBoundingClientRect().width;
    });
    observer.observe(button);
    return () => {
      observer.disconnect();
      widthAnimation.current?.cancel();
    };
  }, []);

  useLayoutEffect(() => {
    const button = trigger.current;
    if (!button) {
      return;
    }

    const previous = widthAnimation.current;
    const from =
      previous?.playState === "running"
        ? button.getBoundingClientRect().width
        : measuredWidth.current;
    previous?.cancel();
    widthAnimation.current = null;

    const to = button.getBoundingClientRect().width;
    measuredWidth.current = to;
    if (reducedMotion || from === undefined || Math.abs(from - to) < 1) {
      return;
    }

    widthAnimation.current = button.animate(
      [{ width: `${from}px` }, { width: `${to}px` }],
      {
        duration: transitions.duration.shorter,
        easing: transitions.easing.easeOut,
      },
    );
  }, [current?.id, current?.title, reducedMotion, transitions]);
  return (
    <Box
      sx={{
        gridArea: "1 / 1",
        position: "sticky",
        top: (theme) => theme.spacing(1),
        zIndex: 2,
        justifySelf: "end",
        alignSelf: "start",
        maxWidth: "min(100%, 22rem)",
      }}
    >
      <Button
        id={buttonId}
        ref={trigger}
        variant="outlined"
        size="small"
        startIcon={current && <ListAltOutlined />}
        endIcon={current && <ExpandMoreRounded />}
        aria-label={label}
        aria-description={current?.title}
        aria-haspopup="menu"
        aria-expanded={Boolean(anchor)}
        aria-controls={anchor ? menuId : undefined}
        onClick={(event) => setAnchor(event.currentTarget)}
        sx={{
          maxWidth: "100%",
          minWidth: 36,
          overflow: "hidden",
          px: current ? undefined : 0.75,
          bgcolor: "background.paper",
        }}
      >
        {current ? (
          <Typography
            key={current.id}
            className="library-enter"
            variant="inherit"
            component="span"
            noWrap
            dir="auto"
          >
            {current.title}
          </Typography>
        ) : (
          <ListAltOutlined fontSize="small" />
        )}
      </Button>
      <Menu
        anchorEl={anchor}
        open={Boolean(anchor)}
        onClose={() => setAnchor(null)}
        slotProps={{
          list: { id: menuId, "aria-labelledby": buttonId },
          transition: {
            onExited: () => {
              const id = target.current;
              target.current = null;
              if (id) {
                document.getElementById(id)?.scrollIntoView({
                  behavior: reducedMotion ? "instant" : "smooth",
                  block: "start",
                });
              }
            },
          },
          paper: { sx: { maxWidth: "min(26rem, calc(100% - 2rem))" } },
        }}
      >
        {entries.map(({ id, title }) => (
          <MenuItem
            key={id}
            selected={id === active}
            aria-current={id === active ? "location" : undefined}
            onClick={() => {
              target.current = id;
              setAnchor(null);
            }}
            sx={{ whiteSpace: "normal", overflowWrap: "anywhere" }}
          >
            <bdi>{title}</bdi>
          </MenuItem>
        ))}
      </Menu>
    </Box>
  );
}
