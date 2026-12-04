import DeleteOutlined from "@mui/icons-material/DeleteOutlined";
import EditOutlined from "@mui/icons-material/EditOutlined";
import MoreHoriz from "@mui/icons-material/MoreHoriz";
import SchoolOutlined from "@mui/icons-material/SchoolOutlined";
import {
  Box,
  Divider,
  IconButton,
  ListItemIcon,
  Menu,
  MenuItem,
  Stack,
  Typography,
} from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import CourseLessons from "./CourseLessons";
import DeleteLibraryItemDialog from "./DeleteLibraryItemDialog";
import LibraryBreadcrumbs from "./LibraryBreadcrumbs";
import CourseEditor from "./CourseEditor";
import LibrarySurface, { LibraryLoading } from "./LibrarySurface";
import { courseCoverUrl, libraryQueryKey, readCourse } from "./libraryApi";
import { libraryPath } from "./libraryRoutes";

export default function CoursePage(account: AccountPage) {
  const { id = "" } = useParams();
  return <CourseShelf key={id} {...account} id={id} />;
}

function CourseShelf({ id, user, session }: AccountPage & { id: string }) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [dialog, setDialog] = useState<"edit" | "delete" | null>(null);
  const shelf = useQuery({
    queryKey: libraryQueryKey(user.id, "category", id),
    queryFn: ({ signal }) => readCourse(id, signal),
    retry: false,
  });
  if (!shelf.data) {
    return (
      <LibraryLoading error={shelf.error} retry={() => void shelf.refetch()} />
    );
  }
  const { category, lessons } = shelf.data;
  const cover = courseCoverUrl(category);
  const credentials = { userId: user.id, requestToken: session.requestToken };
  const close = () => setDialog(null);
  return (
    <LibrarySurface>
      <LibraryBreadcrumbs current={category.title} />
      <Stack spacing={1.5}>
        <Stack
          direction="row"
          spacing={{ xs: 1.5, sm: 2.5 }}
          sx={{ alignItems: "center" }}
        >
          {cover && (
            <Box
              component="img"
              alt=""
              src={cover}
              sx={{
                width: { xs: 72, sm: 128 },
                aspectRatio: "4 / 3",
                objectFit: "cover",
                borderRadius: 1.5,
                flexShrink: 0,
              }}
            />
          )}
          <Stack spacing={0.75} sx={{ minWidth: 0, flex: 1 }}>
            <Typography
              component="h1"
              variant="h3"
              sx={{
                fontSize: { xs: "1.75rem", sm: "2.45rem" },
                overflowWrap: "anywhere",
              }}
            >
              <bdi>{category.title}</bdi>
            </Typography>
            {category.authorName && (
              <Stack
                direction="row"
                spacing={0.75}
                sx={{ alignItems: "center", color: "text.secondary" }}
              >
                <SchoolOutlined fontSize="small" />
                <Typography variant="body2" sx={{ overflowWrap: "anywhere" }}>
                  <bdi>{category.authorName}</bdi>
                </Typography>
              </Stack>
            )}
          </Stack>
          {user.isAdmin && (
            <IconButton
              aria-label={t("library.courseActions")}
              aria-haspopup="menu"
              aria-expanded={Boolean(anchor)}
              onClick={(event) => setAnchor(event.currentTarget)}
            >
              <MoreHoriz />
            </IconButton>
          )}
        </Stack>
        {category.description && (
          <Typography
            color="text.secondary"
            sx={{ whiteSpace: "pre-wrap", overflowWrap: "anywhere" }}
          >
            {category.description}
          </Typography>
        )}
      </Stack>
      <Divider />
      <CourseLessons
        courseId={id}
        lessons={lessons}
        user={user}
        session={session}
      />
      <Menu
        open={Boolean(anchor)}
        anchorEl={anchor}
        onClose={() => setAnchor(null)}
      >
        <MenuItem
          onClick={() => {
            setAnchor(null);
            setDialog("edit");
          }}
        >
          <ListItemIcon>
            <EditOutlined fontSize="small" />
          </ListItemIcon>
          {t("library.editCourse")}
        </MenuItem>
        {lessons.length === 0 && (
          <MenuItem
            onClick={() => {
              setAnchor(null);
              setDialog("delete");
            }}
          >
            <ListItemIcon>
              <DeleteOutlined fontSize="small" />
            </ListItemIcon>
            {t("library.delete")}
          </MenuItem>
        )}
      </Menu>
      {dialog === "edit" && (
        <CourseEditor
          {...credentials}
          course={category}
          onClose={close}
          onSaved={close}
        />
      )}
      {dialog === "delete" && (
        <DeleteLibraryItemDialog
          {...credentials}
          item={category}
          collection="categories"
          onClose={close}
          onDeleted={() => void navigate(libraryPath)}
        />
      )}
    </LibrarySurface>
  );
}
