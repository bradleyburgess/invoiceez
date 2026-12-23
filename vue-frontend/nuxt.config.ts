import { version } from "./package.json";

export default defineNuxtConfig({
  ssr: false,
  compatibilityDate: "2025-07-15",
  devtools: { enabled: true },
  modules: ["@nuxt/eslint", "@nuxt/ui"],
  css: ["~/assets/css/tailwind.css"],
  ui: {
    fonts: false,
  },
  colorMode: {
    preference: "dark", // default
    fallback: "light",
    classSuffix: "",
  },
  runtimeConfig: {
    public: {
      apiBaseUrl: process.env.NUXT_API_BASE_URL || "http://localhost:5000",
      appVersion: version,
    },
    app: {
      head: {
        link: [{ rel: "icon", type: "image/svg+xml", href: "/favicon.svg" }],
      },
    },
  },
});
