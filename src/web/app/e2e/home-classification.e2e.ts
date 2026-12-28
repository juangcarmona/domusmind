import { expect, test } from "@playwright/test";

test("one Chats confirmation saves the preview of two homes", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const conversation = "33333333-3333-4333-8333-333333333333";
  const requestId = "44444444-4444-4444-8444-444444444444";
  const proposal = `/api/home/classification-offers/${requestId}`;
  let confirmations = 0;
  const review = {
    expiresAt: "2027-01-01T10:00:00Z", appliedAt: null, canConfirm: true, homes: [
      { home: "Paracuellos", status: "Ready", needsReview: 2, rows: [
        { entityId: "climate.living_room", room: "Living room", kind: "thermostat" },
      ] },
      { home: "Almorox", status: "Ready", needsReview: 0, rows: [
        { entityId: "sensor.east_temperature", room: "Study", kind: "temperature" },
      ] },
    ],
  };
  const turn = {
    text: "Prepare classification for Paracuellos and Almorox",
    createdAt: "2027-01-01T09:00:00Z",
    request: { id: requestId, status: "completed", agent: "gecko", answer: "Review both homes below.", contributions: [] },
  };
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Manager", isCurrentUser: true, isManager: true, role: "Adult" }],
    "/api/agents": [{ id: "gecko", tools: ["propose_home_classification"], delegates: [], enabled: true }],
    "/api/agent-conversations": [],
    [`/api/agent-conversations/${conversation}`]: { id: conversation, turns: [turn], hasOlder: false },
    [proposal]: review,
  };

  await page.setViewportSize({ width: 393, height: 852 });
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "home-classification-fixture"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === proposal + "/confirm" && route.request().method() === "POST") {
      confirmations++;
      await route.fulfill({ json: { ...review, appliedAt: "2027-01-01T09:01:00Z", canConfirm: false } });
      return;
    }
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto(`/chats?conversation=${conversation}&agent=gecko`);
  const card = page.getByRole("region", { name: "Classification proposal" });
  await expect(card.getByText("Paracuellos", { exact: true })).toBeVisible();
  await expect(card.getByText("Almorox", { exact: true })).toBeVisible();
  await card.getByText("See each entity’s room and type").first().click();
  await expect(card.getByText("climate.living_room", { exact: true })).toBeVisible();
  expect(confirmations).toBe(0);
  await card.getByRole("button", { name: "Confirm 2 classifications" }).click();
  await expect(card.getByRole("status")).toHaveText("2 entities were classified.");
  expect(confirmations).toBe(1);
  await expect(card.getByRole("button", { name: "Confirm 2 classifications" })).toHaveCount(0);
});
