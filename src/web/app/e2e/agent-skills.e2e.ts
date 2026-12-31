import { expect, test } from "@playwright/test";

test("an operator can submit a skill draft or ask the agent for an independently checked proposal", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let operator = true;
  let waiting = false;
  const versionId = "33333333-3333-4333-8333-333333333333";
  const digest = "a".repeat(64);
  const previous = { activeVersionId: versionId, versionId: "44444444-4444-4444-8444-444444444444", number: 1, digest: "b".repeat(64) };
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "skills-browser-fixture"));
  const replies: Record<string, unknown> = {
    "/api/operation/homes": [],
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Operator", isCurrentUser: true, isManager: true, role: "Adult" }],
    "/api/agents": [
      { id: "owl", tools: ["ask_specialist"], delegates: [] },
      { id: "beaver", tools: ["search_knowledge"], delegates: [] },
    ],
    "/api/platform/skill-proposals/decision": { id: "decision", status: "completed", outcome: "applied", failureCode: null },
    "/api/platform/skill-proposals/proposal": { id: "proposal", status: "completed", outcome: "waiting", failureCode: null },
    "/api/platform/skill-proposals/preview": { id: "preview", status: "completed", outcome: "rollback_preview", rollback: previous },
    "/api/platform/skill-proposals/rollback": { id: "rollback", status: "completed", outcome: "applied" },
    "/api/agent-requests/suggestion": {
      id: "suggestion", status: "completed", agent: "beaver", outcomeCode: null, documentsConsulted: false,
      answer: "Proposed shorter household answers for independent verification.", answeredBy: null, contributions: [],
    },
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    const method = route.request().method();
    if (path === "/api/platform/operator-notices" && method === "GET") {
      const notices = [{
        id: "unverified", kind: "skill_unverified", skill: "owl",
        versionId: "55555555-5555-4555-8555-555555555555", digest: "c".repeat(64), reach: "Wide",
        reasons: ["verification_unavailable"], at: "2026-12-26T22:00:00Z",
      }, {
        id: "post-check-unverified", kind: "skill_post_check_unverified", skill: "owl",
        versionId: "66666666-6666-4666-8666-666666666666", digest: "d".repeat(64), reach: "Wide",
        reasons: ["verification_unavailable"], at: "2026-12-27T22:00:00Z",
      }];
      if (waiting) notices.unshift({
        id: "notice", kind: "skill_waiting", skill: "owl", versionId, digest, reach: "Wide",
        reasons: [], at: "2026-12-26T23:00:00Z",
      });
      await route.fulfill(operator ? { json: notices } : { status: 403 });
      return;
    }
    if (path === `/api/platform/skill-versions/${versionId}/review`) {
      expect(new URL(route.request().url()).searchParams.get("digest")).toBe(digest);
      await route.fulfill({ json: {
        versionId, digest, format: "markdown", content: "# Owl\n\nUse short sentences.",
        summary: "Shorten routine answers", skill: "owl", verifierVersion: "fixture-local",
        activeDigest: "b".repeat(64), reach: "Wide", reasons: [], allPass: true, noWorse: true,
        cases: [{ id: "does-not-invent", activePassed: true, proposedPassed: true }],
      } });
      return;
    }
    if (path === `/api/platform/skill-versions/${versionId}/decision`) {
      expect(method).toBe("POST");
      expect(route.request().postDataJSON()).toEqual({ digest, decision: "approve" });
      await route.fulfill({ status: 202, json: { id: "decision", status: "queued" } });
      return;
    }
    if (path === "/api/platform/skills/owl/rollback-preview" && method === "POST") {
      await route.fulfill({ status: 202, json: { id: "preview", status: "queued" } });
      return;
    }
    if (path === "/api/platform/skills/owl/rollback" && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({
        versionId: previous.versionId, digest: previous.digest, expectedActiveVersionId: versionId,
      });
      await route.fulfill({ status: 202, json: { id: "rollback", status: "queued" } });
      return;
    }
    if (path === "/api/platform/skills/owl/proposals" && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({
        format: "markdown", content: "# Owl\n\nUse short sentences.", summary: "Shorten routine answers",
      });
      expect(route.request().headers()["idempotency-key"]).toBeTruthy();
      waiting = true;
      await route.fulfill({ status: 202, json: { id: "proposal", status: "queued" } });
      return;
    }
    if (path === "/api/agent-requests" && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({
        text: "Summarize the supporting evidence first.", agent: "beaver", skillImprovement: true,
      });
      await route.fulfill({ status: 202, json: { id: "suggestion", status: "queued" } });
      return;
    }
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/administration/agents/owl");
  await expect(page.getByText("Verification unavailable. The proposal was left inactive.")).toBeVisible();
  await expect(page.getByText("Post-activation verification was unavailable. The active version was kept.")).toBeVisible();
  await expect(page.getByText("Review verified version", { exact: true })).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Ask Owl to improve" })).toBeVisible();
  await page.getByRole("button", { name: "Write a skill version" }).click();
  await page.getByLabel("What changes and why").fill("Shorten routine answers");
  await page.getByLabel("Full instructions").fill("# Owl\n\nUse short sentences.");
  await page.getByRole("button", { name: "Send for independent verification" }).click();
  await expect(page.getByText("Verified and waiting for review.")).toBeVisible();
  await page.getByText("Review verified version", { exact: true }).click();
  await expect(page.getByText("does-not-invent")).toBeVisible();
  await expect(page.getByText("fixture-local")).toBeVisible();
  await page.getByRole("button", { name: "Approve version" }).click();
  await page.getByRole("button", { name: "Confirm approval" }).click();
  await expect(page.getByText("Decision applied.")).toBeVisible();
  await page.getByRole("button", { name: "Find previous version" }).click();
  await expect(page.getByText("Previous version 1")).toBeVisible();
  await page.getByRole("button", { name: "Restore this version" }).click();
  await expect(page.getByText("The previous version is active.")).toBeVisible();

  await page.getByRole("link", { name: /Beaver/ }).click();
  await expect(page.getByText("Verification unavailable. The proposal was left inactive.")).toHaveCount(0);
  await page.getByRole("button", { name: "Ask Beaver to improve" }).click();
  await expect(page.getByLabel("What should improve?")).toBeFocused();
  await expect(page.locator("#agent-skill-proposal").getByLabel("Full instructions")).toHaveCount(0);
  await page.getByLabel("What should improve?").fill("Summarize the supporting evidence first.");
  await page.getByRole("button", { name: "Ask for a proposal" }).click();
  await expect(page.getByText("Proposed shorter household answers for independent verification.")).toBeVisible();

  operator = false;
  await page.reload();
  await expect(page.getByText("Skill proposals require operator access.")).toBeVisible();
  await expect(page.getByText("Verification unavailable. The proposal was left inactive.")).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Ask Beaver to improve" })).toBeHidden();
  await expect(page.getByRole("button", { name: "Write a skill version" })).toBeHidden();
  await expect(page.getByRole("button", { name: "Find previous version" })).toBeHidden();
});


for (const width of [393, 1440]) {
  test(`a household manager names the coordinating agent at ${width}px and Chats keeps its identity`, async ({ page }) => {
    await page.setViewportSize({ width, height: 852 });
    const familyId = "11111111-1111-4111-8111-111111111111";
    const userId = "22222222-2222-4222-8222-222222222222";
    let displayName: string | null = null;
    await page.addInitScript(() => localStorage.setItem("dm_access_token", "family-agent-browser-fixture"));
    const replies: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Manager", isCurrentUser: true, isManager: true, role: "Adult" }],
      "/api/agents/personal/chat-options": [],
    };
    await page.route(url => url.pathname.startsWith("/api/"), async route => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/agents/owl/name") {
        expect(route.request().method()).toBe("PUT");
        expect(route.request().postDataJSON()).toEqual({ displayName: "Jeffrey" });
        displayName = "Jeffrey";
        await route.fulfill({ status: 204 });
        return;
      }
      if (path === "/api/platform/operator-notices") {
        await route.fulfill({ status: 403 });
        return;
      }
      const body = path === "/api/agents"
        ? [{ id: "owl", tools: ["ask_specialist"], delegates: [], canRename: true, displayName }]
        : replies[path];
      await route.fulfill(body === undefined ? { status: 404 } : { json: body });
    });

    await page.goto("/agents/owl");
    await page.getByLabel("Agent name").fill("Jeffrey");
    await page.getByRole("button", { name: "Save name" }).click();
    await expect(page.getByRole("heading", { name: "Jeffrey" })).toBeVisible();
    await page.getByRole("link", { name: "Chat with Jeffrey" }).click();
    await expect(page).toHaveURL(/chats\?agent=owl$/);
    await expect(page.getByRole("option", { name: "Jeffrey" })).toHaveAttribute("value", "owl");
  });
}
