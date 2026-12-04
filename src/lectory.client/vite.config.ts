import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";
import { defineConfig } from "vitest/config";
import launchSettings from "../Lectory.Server/Properties/launchSettings.json" with { type: "json" };
import { brandColors } from "./src/shared/brandColors.ts";

const apiAddress = launchSettings.profiles.http.applicationUrl;

export default defineConfig({
  plugins: [
    react(),
    VitePWA({
      registerType: "prompt",
      injectRegister: false,
      strategies: "injectManifest",
      srcDir: "src",
      filename: "sw.ts",
      injectManifest: {
        globPatterns: ["**/*.{css,html,js,png,svg,woff2}"],
      },
      manifest: {
        id: "/",
        name: "Lectory",
        short_name: "Lectory",
        description: "A self-hosted video lesson library.",
        categories: ["education", "entertainment"],
        lang: "en",
        scope: "/",
        start_url: "/",
        display: "standalone",
        background_color: brandColors.background,
        theme_color: brandColors.teal,
        icons: [
          {
            src: "/icons/lectory-192.png",
            sizes: "192x192",
            type: "image/png",
            purpose: "any",
          },
          {
            src: "/icons/lectory-512.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "any",
          },
          {
            src: "/icons/lectory-maskable-512.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "maskable",
          },
        ],
      },
    }),
  ],
  server: {
    proxy: {
      "/api": { target: apiAddress, ws: true },
      "/health": apiAddress,
    },
  },
  test: {
    environment: "jsdom",
  },
});
