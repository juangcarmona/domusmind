import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const profile = { agent: "suricata", nodeName: "Synthetic node", revision: "11111111-1111-4111-8111-111111111111", nodeId: "22222222-2222-4222-8222-222222222222" };
const id = "33333333-3333-4333-8333-333333333333";
const base = "/api/operator-agents/suricata/isolated";
const observedAt = "2026-12-30T10:00:00Z";

async function open(page: Page, width: number, options: { completed?: boolean; bff?: boolean; failFirst?: boolean } = {}) {
  const state = { allowed: true, stopped: !!options.completed, stopRequested: false, sends: [] as unknown[], cancels: 0 };
  const evidenceJson = JSON.stringify(["memory", "load", "uptime"].map(capability => ({
    requestId: capability, source: `node:synthetic/${capability}`, observedAt, values: { originalValue: "123.5" },
  })));
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => {
    localStorage.setItem("dm_access_token", "operator-fixture"); localStorage.setItem("dm_theme", "light"); localStorage.setItem("i18nextLng", "en");
  });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    if (path === "/api/session/mode") return route.fulfill({ json: { mode: options.bff ? "oidc-bff" : "local-jwt" } });
    if (path === "/api/session/csrf") return route.fulfill({ json: { token: "browser-test-csrf" } });
    if (path === "/api/setup/status") return route.fulfill({ json: { isInitialized: true } });
    if (path === "/api/operation/homes") return route.fulfill({ json: [] });
    if (path === "/api/auth/me") return route.fulfill({ json: { userId: "operator", email: "operator@example.test" } });
    if (path === "/api/families/mine") return route.fulfill({ status: 404 });
    if (path === base) return route.fulfill(state.allowed ? { json: profile } : { status: 403 });
    if (path === `${base}/requests` && request.method() === "POST") {
      const body = request.postDataJSON();
      state.sends.push(body);
      expect(Object.keys(body).sort()).toEqual(["requestId", "revision", "text"]);
      expect(body.revision).toBe(profile.revision);
      if (options.bff) {
        expect(request.headers()["x-csrf-token"]).toBe("browser-test-csrf");
        expect(request.headers().authorization).toBeUndefined();
      }
      if (options.failFirst && state.sends.length === 1) return route.fulfill({ status: 503 });
      return route.fulfill({ status: 202, json: { id } });
    }
    if (path === `${base}/requests/${id}/cancel`) {
      state.cancels++; state.stopRequested = true;
      if (options.bff) expect(request.headers()["x-csrf-token"]).toBe("browser-test-csrf");
      return route.fulfill({ status: 202 }); // An accepted stop has no JSON body and is not a stopped receipt.
    }
    if (path === `${base}/requests/${id}`) return route.fulfill({ json: {
      id, question: "Synthetic diagnosis", status: options.completed ? "completed" : state.stopped ? "Cancelled" : state.stopRequested ? "Stopping" : "Unknown",
      execution: { id, state: options.completed ? "Succeeded" : state.stopped ? "Cancelled" : "Unknown", stopRequested: state.stopRequested,
        processStopped: state.stopped, targetNodeId: profile.nodeId, executorNodeId: profile.nodeId, engineVersion: "2.1.0",
        progress: [{ sequence: 1, state: "Running", observedAt, receivedAt: observedAt }],
        evidenceJson: options.completed ? evidenceJson : null,
        interpretation: options.completed ? "<img src=x onerror=alert('unexpected')> Private interpretation" : null },
    } });
    return route.fulfill({ status: 404 });
  });
  await page.goto(`/administration/machines/suricata/isolated${options.completed ? `?request=${id}` : ""}`);
  return state;
}

for (const width of [320, 1440]) test(`unknown execution blocks another run and accepted stop waits for a receipt at ${width}px`, async ({ page }) => {
  const state = await open(page, width, { bff: width === 1440 });
  await expect(page.getByRole("heading", { name: "Suricata · isolated diagnosis" })).toBeVisible();
  await expect(page.getByText("Synthetic node", { exact: true })).toBeVisible();
  expect(state.sends).toHaveLength(0);
  await page.getByLabel("Diagnosis question").fill("Read the original node evidence.");
  await page.getByRole("button", { name: "Run isolated diagnosis", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`request=${id}`));
  await expect(page.getByText("Stop is unconfirmed; another diagnosis cannot start.")).toBeVisible();
  await expect(page.getByLabel("Diagnosis question")).toBeDisabled();
  await page.getByRole("button", { name: "Request stop", exact: true }).click();
  await expect(page.getByText("Stop requested; waiting for node confirmation.")).toBeVisible();
  await expect(page.getByRole("status").filter({ hasText: /^Cancelled$/ })).toHaveCount(0);
  state.stopped = true;
  await expect(page.getByRole("status").filter({ hasText: /^Cancelled$/ })).toBeVisible();
  await expect(page.getByLabel("Diagnosis question")).toBeEnabled();
  expect(state.sends).toHaveLength(1);
  expect(state.cancels).toBe(1);
  expect(await page.locator(".isolated-suricata").evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  const audit = await new AxeBuilder({ page }).include(".isolated-suricata").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze();
  expect(audit.violations).toEqual([]);
});

test("facts and escaped interpretation disappear when the private profile is revoked", async ({ page }) => {
  const state = await open(page, 1440, { completed: true });
  await expect(page.getByRole("region", { name: "Original readings", exact: true })).toBeVisible();
  await expect(page.getByRole("region", { name: "Suricata interpretation", exact: true })).toContainText("<img");
  await expect(page.locator(".isolated-suricata img")).toHaveCount(0);
  state.allowed = false;
  await expect(page.getByRole("alert")).toContainText("Node data is hidden.");
  await expect(page.getByRole("region", { name: "Original readings", exact: true })).toHaveCount(0);
  await expect(page.getByRole("region", { name: "Suricata interpretation", exact: true })).toHaveCount(0);
  await expect(page.getByRole("textbox")).toHaveCount(0);
});

test("an unconfirmed submission retries the same request identity and never retries automatically", async ({ page }) => {
  const state = await open(page, 1440, { failFirst: true });
  await page.getByLabel("Diagnosis question").fill("Read the original node evidence.");
  await page.getByRole("button", { name: "Run isolated diagnosis", exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("Retry recovers the same request.");
  await expect(page.getByLabel("Diagnosis question")).toHaveAttribute("readonly");
  expect(state.sends).toHaveLength(1);
  await page.getByRole("button", { name: "Recover the same request", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`request=${id}`));
  expect(state.sends).toHaveLength(2);
  expect(state.sends[0]).toEqual(state.sends[1]);
});
