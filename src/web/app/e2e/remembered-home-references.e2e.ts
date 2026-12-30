import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

const familyId = "11111111-1111-4111-8111-111111111111";
const accountId = "22222222-2222-4222-8222-222222222222";
const factId = "33333333-3333-4333-8333-333333333333";
const endpoint = "/api/knowledge/home-references";

for (const viewport of [{ width: 1440, height: 900 }, { width: 393, height: 852 }]) {
  test(`a member can review and undo a private boiler reference at ${viewport.width}px`, async ({ page }, testInfo) => {
    await page.setViewportSize(viewport);
    await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));

    const replies: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId: accountId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [
        { memberId: accountId, familyId, name: "Synthetic member", isCurrentUser: true, role: "Adult" },
      ],
    };
    let saved = true;
    let removalAttempt = 0;
    await page.route(url => url.pathname.startsWith("/api/"), async route => {
      const path = new URL(route.request().url()).pathname;
      if (path === endpoint) {
        expect(route.request().method()).toBe("GET");
        return route.fulfill({ json: saved
          ? [{ id: factId, kind: "boiler", home: "Paracuellos", confirmedAt: "2026-12-30T09:00:00Z" }] : [] });
      }
      if (path === `${endpoint}/${factId}`) {
        expect(route.request().method()).toBe("DELETE");
        removalAttempt += 1;
        if (removalAttempt === 1) return route.fulfill({ status: 503 });
        saved = false;
        return route.fulfill({ status: 204 });
      }
      return route.fulfill({ json: replies[path] ?? [] });
    });

    await page.goto("/chats?remembered=1");
    const panel = page.getByRole("region", { name: "Remembered references" });
    await expect(panel.getByText("Boiler in Paracuellos")).toBeVisible();
    await expect(panel.getByText("Only for you")).toBeVisible();
    expect((await new AxeBuilder({ page }).include("#remembered-home-references").analyze()).violations).toEqual([]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(viewport.width);
    await testInfo.attach(`remembered-reference-${viewport.width}`, {
      body: await page.screenshot(), contentType: "image/png",
    });

    await panel.getByRole("button", { name: "Forget reference" }).click();
    await expect(panel.getByRole("alert")).toBeVisible();
    await expect(panel.getByText("Boiler in Paracuellos")).toBeVisible();
    await panel.getByRole("button", { name: "Forget reference" }).click();
    await expect(panel.getByText("No private home references yet.")).toBeVisible();
    await page.reload();
    await expect(panel.getByText("No private home references yet.")).toBeVisible();
    await page.getByRole("button", { name: "Back to chat" }).click();
    await expect(page.getByRole("textbox", { name: "Your question" })).toBeVisible();
    expect(removalAttempt).toBe(2);
  });
}
