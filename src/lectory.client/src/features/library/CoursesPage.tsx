import AddOutlined from "@mui/icons-material/AddOutlined";
import { Fab, Menu, MenuItem, Tooltip } from "@mui/material";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useSearchParams } from "react-router-dom";
import type { AccountPage } from "../accounts/AccountPageLayout";
import usePageTitle from "../../shared/usePageTitle";
import {
  importCardsKey,
  readImportCards,
  type ImportCard,
} from "./courseTransferApi";
import CatalogShelf from "./CatalogShelf";
import CourseImportDialog from "./CourseImportDialog";
import CourseEditor from "./CourseEditor";
import LibrarySurface from "./LibrarySurface";
import { catalogKey, libraryQueryKey } from "./libraryApi";
import { coursePath } from "./libraryRoutes";

export default function CoursesPage({ user, session }: AccountPage) {
  const { t } = useTranslation();
  const cache = useQueryClient();
  usePageTitle(t("library.heading"));
  const navigate = useNavigate();
  const [adding, setAdding] = useState(false);
  const [importing, setImporting] = useState(false);
  const [menu, setMenu] = useState<HTMLElement | null>(null);
  const [params, setParams] = useSearchParams();
  const transferId = params.get("import") ?? "";
  function updateTransferId(id?: string) {
    const next = new URLSearchParams(params);
    if (id) {
      next.set("import", id);
    } else {
      next.delete("import");
    }
    setParams(next, { replace: true });
  }
  const imports = useQuery({
    queryKey: importCardsKey(user.id),
    enabled: user.isAdmin,
    queryFn: async ({ signal }) => {
      const incoming = await readImportCards(signal);
      const previous = cache.getQueryData<ImportCard[]>(
        importCardsKey(user.id),
      );
      if (
        !previous ||
        previous.some((item) => !incoming.some((entry) => item.id === entry.id))
      ) {
        await cache.invalidateQueries({
          queryKey: catalogKey(user.id),
        });
      }
      return incoming;
    },
    refetchInterval: (query) =>
      query.state.data?.some(
        (item) => item.progress.phase === 0 || item.progress.phase === 3,
      )
        ? 2500
        : false,
  });
  return (
    <LibrarySurface hasFloatingAction={user.isAdmin} showScrollTop>
      <CatalogShelf
        user={user}
        imports={user.isAdmin ? (imports.data ?? []) : []}
      />
      {user.isAdmin && (
        <>
          <Tooltip title={t("library.addCourse")}>
            <Fab
              color="primary"
              aria-label={t("library.addCourse")}
              aria-haspopup="menu"
              aria-expanded={Boolean(menu)}
              onClick={(event) => setMenu(event.currentTarget)}
              sx={(theme) => ({
                position: "fixed",
                insetInlineEnd: { xs: theme.spacing(2), sm: theme.spacing(3) },
                bottom: `calc(env(safe-area-inset-bottom) + ${theme.spacing(2)})`,
                zIndex: 2,
              })}
            >
              <AddOutlined />
            </Fab>
          </Tooltip>
          <Menu
            anchorEl={menu}
            open={menu !== null}
            onClose={() => setMenu(null)}
          >
            <MenuItem
              onClick={() => {
                setMenu(null);
                setAdding(true);
              }}
            >
              {t("library.addCourse")}
            </MenuItem>
            <MenuItem
              onClick={() => {
                setMenu(null);
                setImporting(true);
              }}
            >
              {t("library.transfer.import")}
            </MenuItem>
          </Menu>
        </>
      )}
      {user.isAdmin && (importing || transferId) && (
        <CourseImportDialog
          key={transferId}
          user={user.id}
          token={session.requestToken}
          id={transferId}
          onStarted={() => {
            setImporting(false);
            void cache.invalidateQueries({
              queryKey: libraryQueryKey(user.id),
            });
          }}
          onOpenCourse={(id) => void navigate(coursePath(id))}
          onNewLink={() => {
            updateTransferId();
            setImporting(true);
          }}
          onClose={() => {
            setImporting(false);
            updateTransferId();
          }}
        />
      )}
      {user.isAdmin && adding && (
        <CourseEditor
          userId={user.id}
          requestToken={session.requestToken}
          onClose={() => setAdding(false)}
          onSaved={(id) => {
            setAdding(false);
            void navigate(coursePath(id));
          }}
        />
      )}
    </LibrarySurface>
  );
}
