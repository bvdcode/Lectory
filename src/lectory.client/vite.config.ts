import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";
import { loadEnv } from "vite";
import { defineConfig } from "vitest/config";
import launchSettings from "../Lectory.Server/Properties/launchSettings.json" with { type: "json" };
import { brandColors } from "./src/shared/brandColors.ts";

const config = defineConfig({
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
  test: {
    environment: "jsdom",
  },
});

export default defineConfig(({ mode }) => {
  const { LECTORY_DEV_API_URL } = loadEnv(mode, process.cwd(), "LECTORY_DEV_");
  const target =
    LECTORY_DEV_API_URL || launchSettings.profiles.http.applicationUrl;
  const upstream = { target, changeOrigin: Boolean(LECTORY_DEV_API_URL) };

  return {
    ...config,
    server: {
      proxy: {
        "/api": { ...upstream, ws: true },
        "/health": upstream,
      },
    },
  };
});
