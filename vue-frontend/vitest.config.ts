import { defineConfig } from "vitest/config";
import { defineVitestProject } from "@nuxt/test-utils/config";

export default defineConfig({
  test: {
    projects: [
      {
        test: {
          name: "unit",
          include: ["tests/unit/**/*.spec.ts"],
          environment: "node",
        },
      },
      await defineVitestProject({
        test: {
          name: "nuxt",
          include: ["tests/nuxt/**/*.spec.ts"],
          environment: "nuxt",
          setupFiles: ["./tests/setup.ts"],
          environmentOptions: {
            nuxt: {
              domEnvironment: "happy-dom",
            },
          },
        },
      }),
    ],
  },
});
