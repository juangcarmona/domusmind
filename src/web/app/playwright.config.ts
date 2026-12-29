import { defineConfig, devices } from "@playwright/test";

const reportDirectory = process.env.PLAYWRIGHT_REPORT_DIR ?? "playwright-report";

// The household of the journeys lives in Madrid. The tests and the browser use its day too: on a machine in UTC,
// today is still yesterday during the last hour or two of each day.
const timezoneId = "Europe/Madrid";
process.env.TZ = timezoneId;

const firstRun = "**/household-onboarding.e2e.ts";
const browser = { ...devices["Desktop Chrome"], viewport: { width: 1440, height: 960 } };

export default defineConfig({
  testDir: "./e2e",
  testMatch: "**/*.e2e.ts",
  fullyParallel: false,
  workers: 1,
  forbidOnly: Boolean(process.env.CI),
  // Setup is intentionally one-shot against an empty database; retrying it in
  // the same job would reuse the initialized system rather than test fresh data.
  retries: 0,
  failOnFlakyTests: Boolean(process.env.CI),
  timeout: 90_000,
  expect: { timeout: 10_000 },
  reporter: [
    ["list"],
    ["json", { outputFile: process.env.PLAYWRIGHT_JSON ?? "test-results/results.json" }],
    ["html", { outputFolder: reportDirectory, open: "never" }],
  ],
  outputDir: process.env.PLAYWRIGHT_OUTPUT_DIR ?? "test-results/artifacts",
  use: {
    timezoneId,
    baseURL: process.env.E2E_BASE_URL ?? "http://127.0.0.1:61546",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
    video: "retain-on-failure",
  },
  // The first-run journey needs an empty database, so its project comes first. With one worker, projects run in this order.
  // Within a project, files run by name, which would put this journey after the ones that create the household.
  projects: [
    { name: "first-run", testMatch: firstRun, use: browser },
    { name: "chromium", testIgnore: firstRun, use: browser },
  ],
});
