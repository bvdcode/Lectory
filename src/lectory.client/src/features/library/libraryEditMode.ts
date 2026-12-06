import { createContext, useContext } from "react";

export const LibraryEditModeContext = createContext<{
  editSession: symbol | null;
  toggleEditMode: () => void;
} | null>(null);

export function useLibraryEditMode() {
  const context = useContext(LibraryEditModeContext);
  if (context === null) {
    throw new Error("Library editing requires an authenticated session.");
  }
  return context;
}
