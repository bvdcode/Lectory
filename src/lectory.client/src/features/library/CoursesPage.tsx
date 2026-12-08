import { Button, Stack } from "@mui/material";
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
import CatalogFavoritesShortcut from "./CatalogFavoritesShortcut";
import { readCatalogLocation } from "./catalogLocation";
import CourseImportDialog from "./CourseImportDialog";
import CourseEditor from "./CourseEditor";
import LibrarySurface from "./LibrarySurface";
import { catalogKey, libraryQueryKey } from "./libraryApi";
import { useLibraryEditMode } from "./libraryEditMode";
import { coursePath } from "./libraryRoutes";

export default function CoursesPage({ user, session }: AccountPage) {
  const { t } = useTranslation();
  const { editSession } = useLibraryEditMode();
  const editable = editSession !== null;
  const cache = useQueryClient();
  usePageTitle(t("library.heading"));
  const navigate = useNavigate();
  const [adding, setAdding] = useState(false);
  const [importing, setImporting] = useState(false);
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
    <LibrarySurface
      showScrollTop
      bottomAction={
        <CatalogFavoritesShortcut
          floating
          selection={readCatalogLocation(params)}
        />
      }
    >
      {editable && (
        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{ flexWrap: "wrap", justifyContent: "flex-end" }}
        >
          <Button size="small" onClick={() => setImporting(true)}>
            {t("library.transfer.import")}
          </Button>
          <Button
            size="small"
            variant="outlined"
            onClick={() => setAdding(true)}
          >
            {t("library.addCourse")}
          </Button>
        </Stack>
      )}
      <CatalogShelf
        user={user}
        token={session.requestToken}
        editable={editable}
        imports={editable ? (imports.data ?? []) : []}
      />
      {editable && (importing || transferId) && (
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
      {editable && adding && (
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
