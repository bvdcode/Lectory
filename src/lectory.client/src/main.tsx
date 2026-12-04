import "@fontsource-variable/dm-sans";
import { onlineManager, QueryClientProvider } from "@tanstack/react-query";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import App from "./App";
import { createAppQueryClient } from "./shared/createAppQueryClient";
import "./shared/i18n";
import LocaleThemeProvider from "./shared/LocaleThemeProvider";

const root = document.getElementById("root");
if (root === null) {
  throw new Error("Application root was not found.");
}

onlineManager.setOnline(navigator.onLine);
const queryClient = createAppQueryClient();

createRoot(root).render(
  <StrictMode>
    <LocaleThemeProvider>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <App />
        </BrowserRouter>
      </QueryClientProvider>
    </LocaleThemeProvider>
  </StrictMode>,
);
