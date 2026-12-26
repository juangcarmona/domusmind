import { expect, test } from "@playwright/test";

test("Chats opens agent requests and preserves archived conversations", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const threadId = "33333333-3333-4333-8333-333333333333";
  const createdAtUtc = "2026-12-22T09:00:00Z";
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [
      { memberId: userId, familyId, name: "Synthetic member", isCurrentUser: true, role: "Adult" },
    ],
    "/api/inbox": [{ inboxItemId: "note", rawText: "Retained note", createdAtUtc, proposals: [
      { proposalId: "proposal", title: "Retained proposal", status: "Applied" },
    ] }],
    "/api/chats": [{ chatThreadId: threadId, title: "Retained thread", kind: "Household" }],
    [`/api/chats/${threadId}/messages`]: [{ chatMessageId: "message", authorName: "Synthetic member",
      authorType: "Member", text: "Retained message", createdAtUtc }],
  };
  await page.route("**/api/**", async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/agent-requests" && route.request().method() === "POST") {
      expect(route.request().postDataJSON()).toEqual({ text: "What is on the agenda?" });
      expect(route.request().headers()["idempotency-key"]).toBeTruthy();
      await route.fulfill({ status: 202, json: { id: "request", status: "queued" } });
      return;
    }
    if (path === "/api/agent-requests/request") {
      await route.fulfill({ json: {
        id: "request", status: "completed", outcomeCode: null, answer: "A synthetic agenda answer",
        answeredBy: { endpoint: "fixture-model", kind: "Local" }, contributions: [],
      } });
      return;
    }
    expect(route.request().method()).toBe("GET");
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto("/inbox");
  await expect(page.getByRole("heading", { name: "Notes archive" })).toBeVisible();
  await expect(page.getByText("Retained note")).toBeVisible();
  await expect(page.getByText("Retained proposal")).toBeVisible();
  const desktop = page.getByRole("complementary", { name: "Primary navigation" });
  await expect(desktop.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(desktop.locator('a[href="/inbox"]')).toHaveCount(0);
  await desktop.getByRole("link", { name: "Chats", exact: true }).click();
  await page.getByRole("textbox", { name: "Your question" }).fill("What is on the agenda?");
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page.getByText("A synthetic agenda answer")).toBeVisible();
  await expect(page.getByText("fixture-model")).toBeVisible();

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/chats");
  await page.getByRole("button", { name: "Retained thread" }).click();
  await expect(page.getByText("Retained message")).toBeVisible();
  await expect(page.getByRole("textbox", { name: "Your question" })).toBeVisible();
  await page.getByRole("button", { name: "Open navigation" }).click();
  const mobile = page.getByRole("navigation", { name: "Mobile navigation" });
  await expect(mobile.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(mobile.locator('a[href="/inbox"]')).toHaveCount(0);
  await expect(mobile.getByRole("link", { name: "Chats", exact: true })).toBeVisible();
});
