import { useState, type ReactNode } from "react";
import { LibraryEditModeContext } from "./libraryEditMode";

export default function LibraryEditModeProvider({
  isAdmin,
  children,
}: {
  isAdmin: boolean;
  children: ReactNode;
}) {
  const [session, setSession] = useState<symbol | null>(null);

  function toggleEditMode() {
    if (isAdmin) {
      setSession((current) => (current === null ? Symbol() : null));
    }
  }

  return (
    <LibraryEditModeContext
      value={{ editSession: isAdmin ? session : null, toggleEditMode }}
    >
      {children}
    </LibraryEditModeContext>
  );
}
