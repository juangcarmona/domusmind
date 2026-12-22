import { expect, test } from "@playwright/test";

test("retired sections stay out of desktop and mobile navigation and retain direct history links", async ({ page }) => {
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
    [`/api/families/${familyId}/members`]: [],
    "/api/inbox": [{ inboxItemId: "note", rawText: "Retained note", createdAtUtc, proposals: [
      { proposalId: "proposal", title: "Retained proposal", status: "Applied" },
    ] }],
    "/api/chats": [{ chatThreadId: threadId, title: "Retained thread", kind: "Household" }],
    [`/api/chats/${threadId}/messages`]: [{ chatMessageId: "message", authorName: "Synthetic member",
      authorType: "Member", text: "Retained message", createdAtUtc }],
  };
  await page.route("**/api/**", async route => {
    expect(route.request().method()).toBe("GET");
    const body = replies[new URL(route.request().url()).pathname];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto("/inbox");
  await expect(page.getByRole("heading", { name: "Notes archive" })).toBeVisible();
  await expect(page.getByText("Retained note")).toBeVisible();
  await expect(page.getByText("Retained proposal")).toBeVisible();
  const desktop = page.getByRole("complementary", { name: "Primary navigation" });
  await expect(desktop.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(desktop.locator('a[href="/inbox"], a[href="/chats"]')).toHaveCount(0);

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/chats");
  await page.getByRole("button", { name: "Retained thread" }).click();
  await expect(page.getByText("Retained message")).toBeVisible();
  await expect(page.getByRole("textbox")).toHaveCount(0);
  await page.getByRole("button", { name: "Open navigation" }).click();
  const mobile = page.getByRole("navigation", { name: "Mobile navigation" });
  await expect(mobile.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(mobile.locator('a[href="/inbox"], a[href="/chats"]')).toHaveCount(0);
});
