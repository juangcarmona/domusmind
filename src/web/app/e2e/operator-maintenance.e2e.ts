import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const nodeId = "22222222-2222-4222-8222-222222222222";
const planId = "33333333-3333-4333-8333-333333333333";
const approvalId = "44444444-4444-4444-8444-444444444444";
const recipe = { folder: "clean-folders", name: "clean-folders", version: "2", title: "Remove finished work folders", notes: null, maximumChanges: 3, allowed: true };
const plan = { id: planId, approvalId: null, folder: "clean-folders", applies: false, scheduled: false, createdAt: "2027-01-15T09:00:00Z",
  completedAt: "2027-01-15T09:00:20Z", outcome: "Succeeded", reason: null, changed: 3, kept: 1, failed: 0 };
const items = [...["report-draft", "old-menu", "trip-notes"].map(name => ({ name, result: "Change", reason: "its work is finished" })),
  { name: "garden-plan", result: "Kept", reason: "it has changes that were not saved" }];

async function open(page: Page, width: number, allowed = true, homes = true) {
  const machine = { nodeId, name: "node-a", state: "Enabled", lastSeenAt: "2027-01-15T09:00:00Z", granted: true, asked: false, listedAt: "2027-01-15T08:00:00Z",
    recipes: [recipe], approvals: [] as object[], runs: [] as object[] };
  const calls: string[] = [];
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => {
    localStorage.setItem("dm_access_token", "operator-fixture");
    localStorage.setItem("dm_theme", "light");
    localStorage.setItem("i18nextLng", "en");
  });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    const method = route.request().method();
    if (path === "/api/session/mode") return route.fulfill({ json: { mode: "local-jwt" } });
    if (path === "/api/setup/status") return route.fulfill({ json: { isInitialized: true } });
    if (path === "/api/operation/homes") return route.fulfill(homes ? { json: [] } : { status: 403 });
    if (path === "/api/auth/me") return route.fulfill({ json: { userId: "operator", email: "operator@example.test" } });
    if (path === "/api/operation/recipes") return route.fulfill(allowed ? { json: [machine] } : { status: 403 });
    if (path === `/api/operation/recipes/runs/${planId}`) return route.fulfill({ json: { run: plan, items } });
    if (method === "GET") return route.fulfill({ status: 404 });
    calls.push(`${method} ${path} ${route.request().postData() ?? ""}`.trim());
    if (path.endsWith("/plans")) machine.runs = [plan];
    if (path.endsWith("/approval")) machine.approvals = [{ id: approvalId, ...recipe, current: true, runAt: "03:00", timeZoneId: "Europe/Madrid",
      nextRunAt: "2027-01-16T02:00:00Z", approvedAt: "2027-01-15T09:01:00Z", stopped: false }];
    if (method === "DELETE") machine.approvals = [];
    return route.fulfill(method === "DELETE" ? { status: 204 } : { status: 202, json: { runId: planId } });
  });
  await page.goto("/administration/machines");
  return calls;
}

for (const width of [320, 1440]) test(`the operator reads the list of a recipe, approves it for every night and withdraws it at ${width}px`, async ({ page }) => {
  const calls = await open(page, width);
  await expect(page.getByRole("heading", { name: "node-a" })).toBeVisible();
  await expect(page.getByText("Waits for your approval")).toBeVisible();
  await expect(page.getByRole("button", { name: "Run now" })).toHaveCount(0);
  await page.getByRole("button", { name: "See what it would do" }).click();
  await page.getByRole("button", { name: /^See the list/ }).click();

  const detail = page.getByRole("region", { name: "Remove finished work folders" });
  await expect(detail.getByRole("heading", { name: "It would change 3" })).toBeVisible();
  await expect(detail.getByText("garden-plan")).toBeVisible();
  await expect(detail.getByText("it has changes that were not saved")).toBeVisible();
  expect(await page.locator(".maintenance-page").evaluate(element => element.scrollWidth <= element.clientWidth)).toBe(true);
  const audit = await new AxeBuilder({ page }).include(".maintenance-page").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  expect(audit.violations).toEqual([]);

  await detail.getByRole("button", { name: "Approve" }).click();
  await expect(page.getByText(/^Approved Every day at 03:00/)).toBeVisible();
  await page.getByRole("button", { name: "Run now" }).click();
  await page.getByRole("button", { name: "Withdraw the approval" }).click();
  await expect(page.getByText("Waits for your approval")).toBeVisible();
  expect(calls).toEqual([
    `POST /api/operation/nodes/${nodeId}/recipes/clean-folders/plans {}`,
    `POST /api/operation/recipes/runs/${planId}/approval {"runAt":"03:00"}`,
    `POST /api/operation/recipes/approvals/${approvalId}/runs {}`,
    `DELETE /api/operation/recipes/approvals/${approvalId}`,
  ]);
});

test("someone who does not run the installation sees no machine", async ({ page }) => {
  await open(page, 1440, false);
  await expect(page.getByRole("alert")).toHaveText("This page is only for the operator of the installation.");
  await expect(page.getByRole("button")).toHaveCount(0);
});

test("an operator of the machines alone finds Administration with only its machines", async ({ page }) => {
  await open(page, 1440, true, false);
  await expect(page.getByRole("heading", { name: "node-a" })).toBeVisible();
  await expect(page.getByRole("navigation", { name: "Administration" }).getByRole("link")).toHaveText(["Overview", "Machines"]);
});
