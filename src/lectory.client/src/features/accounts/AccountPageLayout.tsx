import { useStudyLive } from "../library/useStudyLive";
import { Box, Container, Stack } from "@mui/material";
import type { ReactNode } from "react";
import { pageMaxWidth, pagePadding } from "../../shared/pageLayout";
import AccountHeader from "./AccountHeader";
import type { SessionStatus, SessionUser } from "./accountsApi";

export type AccountPage = {
  session: SessionStatus;
  user: SessionUser;
  onLogout: () => void;
  notice: ReactNode;
};

export default function AccountPageLayout({
  session,
  user,
  onLogout,
  notice,
  expanded,
  children,
}: AccountPage & {
  expanded?: boolean;
  children: ReactNode;
}) {
  useStudyLive(user.id);
  return (
    <Stack sx={{ position: "fixed", inset: 0 }}>
      <AccountHeader
        session={session}
        user={user}
        onLogout={onLogout}
        expanded={expanded}
      />
      <Container
        component="main"
        maxWidth={expanded ? false : pageMaxWidth}
        sx={{
          flex: 1,
          minHeight: 0,
          p: expanded ? { ...pagePadding, xs: 0 } : pagePadding,
          display: "flex",
          flexDirection: "column",
          overflow: "hidden",
        }}
      >
        {notice && (
          <Box
            sx={
              expanded
                ? {
                    px: { xs: pagePadding.xs, sm: 0 },
                    pt: { xs: pagePadding.xs, sm: 0 },
                  }
                : undefined
            }
          >
            {notice}
          </Box>
        )}
        {children}
      </Container>
    </Stack>
  );
}
