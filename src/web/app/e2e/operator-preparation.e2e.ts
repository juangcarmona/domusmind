import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const base = "/api/operator-agents/suricata/preparation";
const id = "33333333-3333-4333-8333-333333333333";
const preview = { id, specificationDigest: "a".repeat(64), expiresAt: "2099-12-30T14:00:00Z", confirmed: false, scope: {
  nodeName: "Synthetic node", repositoryFullName: "example/project", repositoryId: 123, baseRevision: "b".repeat(40),
  sourceSha256: "c".repeat(64), runtimeSha256: "d".repeat(64), modelName: "local-test-model", testCommand: "node --test /recipe/tests.mjs",
  allowedPaths: ["src/example.js"], runtimeSeconds: 60, workspaceBytes: 8388608, workspaceInodes: 256, modelCallsLimit: 12, tokensLimit: 20000,
  question: "Prepare a synthetic source change",
} };
async function open(page: Page, width: number, reviewed = false) {
  const state = { allowed: true, ready: true, confirmed: reviewed, confirms: 0, proposals: [] as unknown[], failProposal: false,
    stopping: false, stopped: reviewed };
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => { localStorage.setItem("dm_access_token", "operator-fixture"); localStorage.setItem("dm_theme", "light"); localStorage.setItem("i18nextLng", "en"); });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const request = route.request(); const path = new URL(request.url()).pathname;
    if (path === "/api/session/mode") return route.fulfill({ json: { mode: "local-jwt" } });
    if (path === "/api/setup/status") return route.fulfill({ json: { isInitialized: true } });
    if (path === "/api/operation/homes") return route.fulfill({ json: [] });
    if (path === "/api/auth/me") return route.fulfill({ json: { userId: "operator", email: "operator@example.test" } });
    if (path === "/api/families/mine") return route.fulfill({ status: 404 });
    if (path === base) return route.fulfill(state.allowed ? { json: { revision: "revision-one", nodeId: "node-one", nodeName: "Synthetic node", ready: state.ready } } : { status: 403 });
    if (path === `${base}/proposals`) {
      state.proposals.push(request.postDataJSON());
      expect(Object.keys(request.postDataJSON()).sort()).toEqual(["requestId", "revision", "text"]);
      if (state.failProposal && state.proposals.length === 1) return route.fulfill({ status: 503 });
      return route.fulfill({ json: preview });
    }
    if (path === `${base}/proposals/${id}/confirm`) {
      expect(request.postDataJSON()).toEqual({ specificationDigest: preview.specificationDigest });
      state.confirms++; state.confirmed = true;
      return route.fulfill({ status: 202, json: { id } });
    }
    if (path === `${base}/requests/${id}/cancel`) { state.stopping = true; return route.fulfill({ status: 202 }); }
    if (path === `${base}/requests/${id}`) return route.fulfill({ json: {
      preview: { ...preview, confirmed: state.confirmed }, status: reviewed ? "Succeeded" : state.stopped ? "Cancelled" : state.stopping ? "Stopping" : state.confirmed ? "Running" : "AwaitingConfirmation",
      processStopped: state.stopped || !state.confirmed, executionId: state.confirmed ? id : null, progress: [],
      review: reviewed ? { artifactSha256: "e".repeat(64), changes: [{ path: "src/example.js", kind: "modified", before: "value = 1", after: "<img src=x onerror=alert(1)> value = 2" }],
        untrackedPaths: [], testOutcome: "exited", testCommand: "node --test /recipe/tests.mjs", testExitCode: 0,
        testStartedAt: "2026-12-30T13:00:00Z", testFinishedAt: "2026-12-30T13:00:01Z", testOutputSha256: "f".repeat(64), unverifiedEngineClaims: "<script>unverified claim</script>" } : null,
    } });
    return route.fulfill({ status: 404 });
  });
  await page.goto(`/administration/machines/suricata/preparation${reviewed ? `?request=${id}` : ""}`);
  return state;
}
for (const width of [320, 1440]) test(`preview precedes confirmation and accepted cancellation waits for node at ${width}px`, async ({ page }) => {
  const state = await open(page, width);
  await page.getByLabel("Change to prepare").fill("Prepare a synthetic source change");
  await page.getByRole("button", { name: "Preview scope", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Scope of this preparation" })).toBeVisible();
  expect(state.confirms).toBe(0);
  await page.getByRole("button", { name: "Confirm this preparation", exact: true }).click();
  await expect(page.getByRole("status").filter({ hasText: /^Running$/ })).toBeVisible();
  await expect(page.getByLabel("Change to prepare")).toBeDisabled();
  await page.getByRole("button", { name: "Request stop", exact: true }).click();
  await expect(page.getByText("Stop requested; waiting for node confirmation.")).toBeVisible();
  await expect(page.getByRole("status").filter({ hasText: /^Cancelled$/ })).toHaveCount(0);
  state.stopped = true;
  await expect(page.getByRole("status").filter({ hasText: /^Cancelled$/ })).toBeVisible();
  expect(state.confirms).toBe(1);
  expect(await page.locator(".repository-preparation").evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  expect((await new AxeBuilder({ page }).include(".repository-preparation").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze()).violations).toEqual([]);
});
test("review escapes source and separates witnessed tests from claims, then hides revoked data", async ({ page }) => {
  const state = await open(page, 1440, true);
  await expect(page.getByRole("region", { name: "Captured files", exact: true })).toContainText("<img");
  await expect(page.getByRole("region", { name: "Witnessed test", exact: true })).toContainText("exit: 0");
  await expect(page.getByRole("region", { name: "Unverified engine claims", exact: true })).toContainText("<script>");
  await expect(page.locator(".repository-preparation img, .repository-preparation script")).toHaveCount(0);
  await expect(page.getByRole("button", { name: /apply/i })).toHaveCount(0);
  state.ready = false;
  await expect(page.getByText("The node is unavailable for new preparations.")).toBeVisible();
  await expect(page.getByRole("region", { name: "Captured files", exact: true })).toBeVisible();
  await expect(page.getByLabel("Change to prepare")).toBeDisabled();
  state.allowed = false;
  await expect(page.getByRole("alert")).toContainText("Private data is hidden.");
  await expect(page.getByRole("region", { name: "Captured files", exact: true })).toHaveCount(0);
});
test("an uncertain proposal retries its exact identity without automatic retry", async ({ page }) => {
  const state = await open(page, 1440); state.failProposal = true;
  await page.getByLabel("Change to prepare").fill("Prepare a synthetic source change");
  await page.getByRole("button", { name: "Preview scope", exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("Proposal unconfirmed.");
  expect(state.proposals).toHaveLength(1);
  await page.getByRole("button", { name: "Recover request", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Scope of this preparation" })).toBeVisible();
  expect(state.proposals).toHaveLength(2); expect(state.proposals[1]).toEqual(state.proposals[0]); expect(state.confirms).toBe(0);
  await page.getByRole("button", { name: "Discard preview", exact: true }).click();
  await expect(page.getByRole("button", { name: "Confirm this preparation", exact: true })).toHaveCount(0);
  await expect(page.getByLabel("Change to prepare")).toBeEnabled();
  expect(state.confirms).toBe(0);
});
