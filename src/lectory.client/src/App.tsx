import { Alert, AlertTitle, Button, Container, Stack } from "@mui/material";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  Navigate,
  Outlet,
  Route,
  Routes,
  useLocation,
  useMatch,
  useNavigate,
} from "react-router-dom";
import { readSession, sessionKey } from "./features/accounts/accountsApi";
import AccountPageLayout from "./features/accounts/AccountPageLayout";
import AccountLayout from "./features/accounts/AccountLayout";
import AdminPage from "./features/accounts/AdminPage";
import ProfilePage from "./features/accounts/ProfilePage";
import SignInForm from "./features/accounts/SignInForm";
import useAccountPush from "./features/accounts/useAccountPush";
import UserPreferencesProvider from "./features/accounts/UserPreferencesProvider";
import CoursesPage from "./features/library/CoursesPage";
import CoursePage from "./features/library/CoursePage";
import LessonPage from "./features/library/LessonPage";
import { libraryPath } from "./features/library/libraryRoutes";
import { apiErrorMessage } from "./shared/apiErrorMessage";
import AppInstallPrompt from "./shared/AppInstallPrompt";
import PageProgress from "./shared/PageProgress";
import usePwaInstall from "./shared/usePwaInstall";

export default function App() {
  const { t } = useTranslation();
  const { pathname, search, hash } = useLocation();
  const navigate = useNavigate();
  const [openIdOutcome, setOpenIdOutcome] = useState(() =>
    new URLSearchParams(search).get("openid"),
  );
  const session = useQuery({
    queryKey: sessionKey,
    queryFn: ({ signal }) => readSession(signal),
    retry: false,
    networkMode: "always",
    refetchOnReconnect: true,
  });
  const pwaInstall = usePwaInstall();
  const isLibrary = useMatch(libraryPath) !== null;
  const showInstall = isLibrary && pwaInstall.method !== null;
  const pushPermission = useAccountPush(session.data?.user?.id, showInstall);

  useEffect(() => {
    const next = new URLSearchParams(search);
    if (next.has("openid")) {
      next.delete("openid");
      void navigate(
        { pathname, search: next.toString(), hash },
        { replace: true },
      );
    }
  }, [pathname, search, hash, navigate]);

  const notice =
    openIdOutcome === "failed" ? (
      <Alert
        severity="error"
        onClose={() => setOpenIdOutcome(null)}
        sx={{ mb: 2.5 }}
      >
        {t("auth.openIdError")}
      </Alert>
    ) : null;

  if (!session.data) {
    if (!session.isError) {
      return <PageProgress />;
    }

    return (
      <Container
        component="main"
        maxWidth="sm"
        sx={{ flex: 1, display: "grid", placeItems: "center" }}
      >
        <Stack spacing={2}>
          <Alert severity="error">
            <AlertTitle>{t("auth.loadError")}</AlertTitle>
            {apiErrorMessage(session.error, t)}
          </Alert>
          <Button variant="outlined" onClick={() => void session.refetch()}>
            {t("common.retry")}
          </Button>
        </Stack>
      </Container>
    );
  }

  const { user, requestToken, setupRequired } = session.data;
  if (!user) {
    return (
      <AccountLayout session={session.data}>
        {notice}
        <SignInForm key={String(setupRequired)} session={session.data} />
      </AccountLayout>
    );
  }

  const account = {
    session: session.data,
    user,
    notice,
    onLogout: () => setOpenIdOutcome(null),
  };
  return (
    <UserPreferencesProvider key={user.id} user={user}>
      <Routes>
        <Route
          element={
            <AccountPageLayout expanded {...account}>
              <Outlet />
            </AccountPageLayout>
          }
        >
          <Route path={libraryPath} element={<CoursesPage {...account} />} />
          <Route
            path={`${libraryPath}/categories/:id`}
            element={<CoursePage {...account} />}
          />
          <Route
            path={`${libraryPath}/lessons/:id`}
            element={<LessonPage {...account} />}
          />
        </Route>
        <Route
          element={
            <AccountPageLayout {...account}>
              <Outlet />
            </AccountPageLayout>
          }
        >
          <Route
            path="/profile"
            element={
              <ProfilePage
                session={session.data}
                user={user}
                pushPermission={pushPermission}
              />
            }
          />
          <Route
            path="/admin"
            element={
              user.isAdmin ? (
                <AdminPage requestToken={requestToken} />
              ) : (
                <Navigate to={libraryPath} replace />
              )
            }
          />
        </Route>
        <Route path="*" element={<Navigate to={libraryPath} replace />} />
      </Routes>
      <AppInstallPrompt open={showInstall} {...pwaInstall} />
    </UserPreferencesProvider>
  );
}
