import { expect, test } from "@playwright/test";

test("a child acknowledges who can read their personal agent draft before creation", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let drafts: object[] = [];
  await page.setViewportSize({ width: 393, height: 852 });
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "personal-draft-browser-fixture"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Member", isCurrentUser: true, isManager: false, role: "Child" }],
    "/api/agents": [{ id: "owl", tools: [], delegates: [] }],
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/agents/personal-drafts" && route.request().method() === "POST") {
      const input = route.request().postDataJSON();
      expect(input).toEqual({ name: "Sketchbook", purpose: "Help me plan drawing practice", acknowledgedChildDisclosure: true });
      const draft = { id: userId, revision: familyId, canEdit: true, name: input.name, purpose: input.purpose };
      drafts = [draft];
      await route.fulfill({ status: 201, json: draft });
      return;
    }
    const body = path === "/api/agents/personal-drafts" ? { child: true, drafts } : replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto("/agents");
  await page.getByRole("link", { name: "Personal agents" }).click();
  await expect(page.getByText("The adults who manage your household can read your new personal agent drafts.")).toBeVisible();
  await page.getByRole("button", { name: "Create draft" }).click();
  await expect(page.getByLabel("Agent name")).toBeDisabled();
  await page.getByLabel("I understand who can read my draft.").check();
  await page.getByLabel("Agent name").fill("Sketchbook");
  await page.getByLabel("What do you want this agent to help you with?").fill("Help me plan drawing practice");
  await page.getByRole("button", { name: "Save draft" }).click();
  await expect(page.getByRole("heading", { name: "Sketchbook" })).toBeVisible();
  await expect(page.getByText("Drafts cannot access data, take actions or join chats.")).toBeVisible();
  await expect(page.getByRole("link", { name: /chat with sketchbook/i })).toHaveCount(0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(393);
});
