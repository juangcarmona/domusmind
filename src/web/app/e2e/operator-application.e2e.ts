import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const preparation = "/api/operator-agents/suricata/preparation";
const application = "/api/operator-agents/suricata/application";
const parent = "33333333-3333-4333-8333-333333333333";
const id = "44444444-4444-4444-8444-444444444444";
const artifact = "e".repeat(64);
const scope = { preparationId: parent, preparationExecutionId: parent, artifactSha256: artifact,
  nodeId: "node-one", nodeName: "Synthetic node", targetLabel: "Synthetic checkout", repositoryFullName: "example/project", repositoryId: 123,
  baseRevision: "b".repeat(40), sourcePath: "src/example.js", beforeSha256: "a".repeat(64), afterSha256: "f".repeat(64),
  before: "export const value = 1", after: "<img src=x onerror=alert(1)> value = 2", runtimeSeconds: 10, maximumFileBytes: 16384 };
async function open(page: Page, width: number) {
  const state = { allowed: true, ready: true, status: "AwaitingConfirmation", confirms: 0, proposals: [] as unknown[], failProposal: false };
  await page.setViewportSize({ width, height: 900 });
  await page.addInitScript(() => { localStorage.setItem("dm_access_token", "operator-fixture"); localStorage.setItem("dm_theme", "light"); localStorage.setItem("i18nextLng", "en"); });
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const request = route.request(); const path = new URL(request.url()).pathname;
    if (path === "/api/session/mode") return route.fulfill({ json: { mode: "local-jwt" } });
    if (path === "/api/setup/status") return route.fulfill({ json: { isInitialized: true } });
    if (path === "/api/operation/homes") return route.fulfill({ json: [] });
    if (path === "/api/auth/me") return route.fulfill({ json: { userId: "operator", email: "operator@example.test" } });
    if (path === preparation) return route.fulfill({ json: { revision: "preparation-revision", nodeId: "node-one", nodeName: "Synthetic node", ready: true } });
    if (path === `${preparation}/requests/${parent}`) return route.fulfill({ json: {
      preview: { id: parent, specificationDigest: artifact, expiresAt: "2099-12-30T14:00:00Z", confirmed: true, scope: {
        nodeName: "Synthetic node", repositoryFullName: "example/project", repositoryId: 123, baseRevision: scope.baseRevision,
        sourceSha256: artifact, modelName: "local-test-model", testCommand: "node --test /recipe/tests.mjs", allowedPaths: [scope.sourcePath],
        runtimeSeconds: 60, workspaceBytes: 8388608, workspaceInodes: 256, modelCallsLimit: 12, tokensLimit: 20000, question: "Prepare a source change" } },
      status: "Succeeded", processStopped: true, executionId: parent, progress: [], review: { artifactSha256: artifact,
        changes: [{ path: scope.sourcePath, kind: "modified", before: scope.before, after: scope.after }], untrackedPaths: [],
        testOutcome: "exited", testExitCode: 0, testCommand: "node --test /recipe/tests.mjs", testStartedAt: null, testFinishedAt: null,
        testOutputSha256: artifact, unverifiedEngineClaims: null } } });
    if (path === `${application}/profile`) return route.fulfill(state.allowed
      ? { json: { revision: "application-revision", nodeId: "node-one", nodeName: "Synthetic node", ready: state.ready } } : { status: 403 });
    const preview = { id, specificationDigest: "c".repeat(64), expiresAt: "2099-12-30T14:00:00Z", scope,
      confirmed: state.confirms > 0, rootWorkId: state.confirms > 0 ? id : null };
    if (path === `${application}/proposals`) {
      state.proposals.push(request.postDataJSON());
      expect(Object.keys(request.postDataJSON()).sort()).toEqual(["artifactSha256", "preparationId", "requestId", "revision"]);
      expect(request.postDataJSON()).toMatchObject({ preparationId: parent, revision: "application-revision", artifactSha256: artifact });
      if (state.failProposal && state.proposals.length === 1) return route.fulfill({ status: 503 });
      return route.fulfill({ json: preview });
    }
    if (path === `${application}/proposals/${id}/confirm`) {
      expect(request.postDataJSON()).toEqual({ specificationDigest: preview.specificationDigest });
      state.confirms++; state.status = "Succeeded"; return route.fulfill({ status: 202, json: { id } });
    }
    if (path === `${application}/requests/${id}`) return route.fulfill({ json: { preview, status: state.status,
      processStopped: true, executionId: state.confirms ? id : null, observation: state.confirms ? { outcome: state.status === "Unknown" ? "unknown" : "applied",
        operationFinished: true, observedSha256: scope.afterSha256, observedBaseRevision: scope.baseRevision, observedAt: "2026-12-30T15:00:00Z" } : null } });
    return route.fulfill({ status: 404 });
  });
  await page.goto(`/administration/machines/suricata/preparation?request=${parent}`); return state;
}
for (const width of [320, 1440]) test(`exact file preview needs a separate confirmation at ${width}px`, async ({ page }) => {
  const state = await open(page, width);
  await page.getByRole("button", { name: "Preview file application", exact: true }).click();
  await expect(page.getByRole("region", { name: "File replacement", exact: true })).toContainText(scope.sourcePath);
  await expect(page.getByRole("region", { name: "File replacement", exact: true })).toContainText(scope.after);
  expect(state.confirms).toBe(0);
  await expect(page.locator(".repository-preparation img, .repository-preparation script")).toHaveCount(0);
  await page.getByRole("button", { name: "Confirm this file replacement", exact: true }).click();
  await expect(page.getByRole("region", { name: "Observed result", exact: true })).toContainText(scope.afterSha256);
  expect(state.confirms).toBe(1);
  expect(await page.locator(".repository-preparation").evaluate(el => el.scrollWidth <= el.clientWidth)).toBe(true);
  expect((await new AxeBuilder({ page }).include(".repository-preparation").withTags(["wcag2a", "wcag2aa", "wcag21aa"]).analyze()).violations).toEqual([]);
});
test("an uncertain preview reuses its identity and discarding it cannot apply the artifact", async ({ page }) => {
  const state = await open(page, 1440); state.failProposal = true;
  await page.getByRole("button", { name: "Preview file application", exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("Operation unconfirmed");
  expect(state.proposals).toHaveLength(1);
  await page.getByRole("button", { name: "Recover application preview", exact: true }).click();
  await expect(page.getByRole("button", { name: "Confirm this file replacement", exact: true })).toBeVisible();
  expect(state.proposals).toHaveLength(2); expect(state.proposals[1]).toEqual(state.proposals[0]); expect(state.confirms).toBe(0);
  await page.getByRole("button", { name: "Discard application preview", exact: true }).click();
  await expect(page.getByRole("button", { name: "Confirm this file replacement", exact: true })).toHaveCount(0);
  expect(state.confirms).toBe(0);
});
test("unknown has no retry action and revocation hides private application data", async ({ page }) => {
  const state = await open(page, 1440);
  await page.getByRole("button", { name: "Preview file application", exact: true }).click();
  await page.getByRole("button", { name: "Confirm this file replacement", exact: true }).click();
  state.status = "Unknown"; await page.reload();
  await expect(page.getByText("The result is uncertain. The write will not repeat.", { exact: false })).toBeVisible();
  await expect(page.getByRole("button", { name: "Confirm this file replacement", exact: true })).toHaveCount(0);
  state.ready = false;
  await expect(page.getByRole("region", { name: "Observed result", exact: true })).toBeVisible();
  state.allowed = false;
  await expect(page.getByText("This application is unavailable.")).toBeVisible();
  await expect(page.getByRole("region", { name: "File replacement", exact: true })).toHaveCount(0);
  expect(state.confirms).toBe(1);
});
