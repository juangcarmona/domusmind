import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const profile = { agent: "suricata", nodeName: "Synthetic node", revision: "11111111-1111-4111-8111-111111111111", nodeId: "22222222-2222-4222-8222-222222222222" };
const id = "33333333-3333-4333-8333-333333333333";
const base = "/api/operator-agents/suricata";

async function open(page: Page, width: number, allowed = true) {
  let status = "queued";
  let sends = 0;
  let cancels = 0;
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => {
    localStorage.setItem("dm_access_token", "operator-fixture");
    localStorage.setItem("dm_theme", "light");
    localStorage.setItem("i18nextLng", "en");
  });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/session/mode") return route.fulfill({ json: { mode: "local-jwt" } });
    if (path === "/api/setup/status") return route.fulfill({ json: { isInitialized: true } });
    if (path === "/api/operation/homes") return route.fulfill({ json: [] });
    if (path === "/api/auth/me") return route.fulfill({ json: { userId: "operator", email: "operator@example.test" } });
    if (path === "/api/families/mine") return route.fulfill({ status: 404 });
    if (path === base) return route.fulfill(allowed ? { json: profile } : { status: 403 });
    if (path === `${base}/requests` && route.request().method() === "POST") {
      sends++;
      expect(route.request().postDataJSON()).toMatchObject({ text: "How is the node?", revision: profile.revision });
      return route.fulfill({ status: 202, json: { id } });
    }
    if (path === `${base}/requests/${id}/cancel`) {
      cancels++;
      status = "cancelled";
      return route.fulfill({ status: 204 });
    }
    if (path === `${base}/requests/${id}`) return route.fulfill({ json: { id, question: "How is the node?", status, answer: null } });
    return route.fulfill({ status: 404 });
  });
  await page.goto("/administration/machines/suricata");
  return { counts: () => ({ sends, cancels }) };
}

for (const width of [320, 1440]) test(`operator without a household asks and cancels at ${width}px`, async ({ page }) => {
  const fixture = await open(page, width);
  await expect(page.getByRole("heading", { name: "Suricata" })).toBeVisible();
  await expect(page.getByText("Synthetic node", { exact: true })).toBeVisible();
  const question = page.getByLabel("Ask Suricata");
  await question.fill("How is the node?");
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`request=${id}`));
  await expect(page.getByText("How is the node?", { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Cancel", exact: true }).click();
  await expect(page.getByRole("status")).toHaveText("Cancelled");
  expect(fixture.counts()).toEqual({ sends: 1, cancels: 1 });
  expect(await page.locator(".personal-agent-chat").evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  const audit = await new AxeBuilder({ page }).include(".personal-agent-chat").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  expect(audit.violations).toEqual([]);
});

test("an unavailable operator profile shows no composer or technical evidence", async ({ page }) => {
  await open(page, 1440, false);
  await expect(page.getByRole("alert")).toContainText("This chat is unavailable.");
  await expect(page.getByRole("textbox")).toHaveCount(0);
});
