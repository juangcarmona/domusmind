import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const familyId = "11111111-1111-4111-8111-111111111111";
const userId = "22222222-2222-4222-8222-222222222222";
const versionId = "33333333-3333-4333-8333-333333333333";
const digest = "a".repeat(64);

async function open(page: Page, width: number, broken = false) {
  const changes: string[] = [];
  const grants = { source: true, execution: true, publication: true };
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "operator@example.test" },
    "/api/families/mine": { familyId, name: "Example household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Operator", isCurrentUser: true, isManager: true, role: "Adult" }],
    "/api/operation/homes": [{ id: "h", homeId: "h", name: "Second home", configured: true, enabled: false, assignedFamilyId: null, revision: 1,
      readState: { authorized: false, verified: false }, catalogue: { authorized: false, verified: false } }],
    "/api/operation/recipes": [],
    "/api/operation/nodes": { nodes: [{ id: "n", name: "node-a", state: "Enabled", freshness: "Unknown" }] },
    "/api/agents": [{ id: "beaver", tools: [], delegates: [], enabled: true }],
    "/api/platform/triggers/": [{ id: "t", job: "source-change-summary", state: "enabled", atLocal: "07:30", timeZoneId: "Europe/Madrid", nextOccurrence: null, owner: userId, grants }],
    "/api/platform/triggers/t/occurrences": [{ id: "r", dueAt: "2027-01-14T06:30:00Z", status: "did_not_run", cause: "start_window_passed", delivery: "none",
      draft: null, result: null, retryOf: null, owner: userId, origin: "scheduled", definitionRevision: 1, grants }],
    "/api/platform/operator-notices": [{ id: "w", kind: "skill_waiting", skill: "beaver", versionId, digest, reach: "Wide", reasons: [], at: "2027-01-14T09:00:00Z" }],
    [`/api/platform/skill-versions/${versionId}/review`]: { versionId, digest, skill: "beaver", format: "markdown", content: "", summary: "Cite the page",
      reach: "Wide", reasons: [], verifierVersion: "v", activeDigest: digest, allPass: true, noWorse: true, cases: [], state: "WAITING" },
  };
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => {
    localStorage.setItem("dm_access_token", "operator-fixture");
    localStorage.setItem("i18nextLng", "en");
  });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (route.request().method() !== "GET") changes.push(path);
    if (broken && path === "/api/platform/triggers/") return route.fulfill({ status: 500 });
    return route.fulfill(replies[path] === undefined ? { status: 404 } : { json: replies[path] });
  });
  await page.goto("/administration");
  return changes;
}

for (const width of [320, 1440]) test(`the operator sees what waits and what needs attention at ${width}px`, async ({ page }) => {
  const changes = await open(page, width);
  const waiting = page.getByRole("region", { name: "Waiting for your decision" });
  const attention = page.getByRole("region", { name: "Needs attention" });
  await expect(waiting.getByRole("listitem")).toHaveText([/Beaver.*New version to review/]);
  await expect(attention.getByRole("listitem")).toHaveText([/node-a.*State unknown/, /Agenda summary.*Did not run/, /Second home.*Connection not verified/]);
  await expect(page.getByRole("main").getByRole("button")).toHaveCount(0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  const audit = await new AxeBuilder({ page }).include(".administration-page").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  expect(audit.violations).toEqual([]);

  for (const [name, address] of [["Agenda summary", /\/administration\/automations$/], ["Second home", /\/administration\/connections$/], ["Beaver", /\/administration\/agents\/beaver$/]] as const) {
    await page.getByRole("navigation", { name: "Administration" }).getByRole("link", { name: "Overview" }).click();
    await page.getByRole("region").getByRole("link", { name, exact: true }).click();
    await expect(page).toHaveURL(address);
  }
  expect(changes).toEqual([]);
});

test("the overview names a source that it could not read", async ({ page }) => {
  await open(page, 1440, true);
  await expect(page.getByRole("alert")).toHaveText("This could not be read: Automations. Its state is unknown.");
  await expect(page.getByRole("region", { name: "Waiting for your decision" })).toBeVisible();
});
