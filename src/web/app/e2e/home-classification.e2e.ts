import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

for (const width of [320, 1440]) {
  test(`one Chats confirmation saves the preview of two homes at ${width}px`, async ({ page }) => {
    const { card, confirmations } = await openReview(page, width);
    await expect(page.locator("html")).toHaveAttribute("data-theme", width >= 1000 ? "dark" : "light");
    await expect(card.getByRole("heading", { name: "Puertoluna" })).toBeVisible();
    await expect(card.getByRole("heading", { name: "Aldeaclara" })).toBeVisible();
    await expect(card.getByText("2 entities in the batch")).toBeVisible();
    await expect(card.locator("time")).toHaveAttribute("datetime", "2027-01-01T10:00:00Z");
    const puertoluna = card.getByRole("article").filter({ has: page.getByRole("heading", { name: "Puertoluna" }) });
    const details = puertoluna.getByText("See each entity’s room and type");
    await details.focus();
    await details.press("Enter");
    await expect(puertoluna.getByRole("heading", { name: "Living room" })).toBeVisible();
    await expect(puertoluna.getByText("climate.living_room_thermostat_with_a_long_zigbee_registry_identifier", { exact: true })).toBeVisible();
    const cardFits = await card.evaluate(element => element.scrollWidth <= element.clientWidth);
    expect(cardFits).toBe(true);
    const accessibility = await new AxeBuilder({ page }).include(".home-classification-review")
      .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]).analyze();
    expect(accessibility.violations).toEqual([]);
    expect(confirmations()).toBe(0);
    await card.getByRole("button", { name: "Confirm 2 classifications" }).click();
    await expect(card.getByRole("status")).toHaveText("2 entities were classified.");
    await expect(card.locator("time")).toHaveAttribute("datetime", "2027-01-01T09:01:00Z");
    expect(confirmations()).toBe(1);
    await expect(card.getByRole("button", { name: "Confirm 2 classifications" })).toHaveCount(0);
  });
}

test("Chats disables confirmation when the visible proposal expires", async ({ page }) => {
  const { card, confirmations } = await openReview(page, 393);
  const confirm = card.getByRole("button", { name: "Confirm 2 classifications" });
  await expect(confirm).toBeEnabled();
  await page.clock.fastForward(10 * 60 * 1000);
  await expect(confirm).toBeDisabled();
  await expect(card.getByRole("alert")).toContainText("The proposal has expired.");
  expect(confirmations()).toBe(0);
});

async function openReview(page: Page, width: number, answer = "Review both homes below.") {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const conversation = "33333333-3333-4333-8333-333333333333";
  const requestId = "44444444-4444-4444-8444-444444444444";
  const proposal = `/api/home/classification-offers/${requestId}`;
  let confirmations = 0;
  const review = {
    expiresAt: "2027-01-01T10:00:00Z", appliedAt: null, canConfirm: true, homes: [
      { home: "Puertoluna", status: "Ready", needsReview: 2, rows: [
        { entityId: "climate.living_room_thermostat_with_a_long_zigbee_registry_identifier", room: "Living room", kind: "thermostat" },
      ] },
      { home: "Aldeaclara", status: "Ready", needsReview: 0, rows: [
        { entityId: "sensor.east_temperature", room: "Study", kind: "temperature" },
      ] },
    ],
  };
  const turn = {
    text: "Prepare classification for Puertoluna and Aldeaclara",
    createdAt: "2027-01-01T09:00:00Z",
    request: { id: requestId, status: "completed", agent: "gecko", answer, contributions: [] },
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

  await page.clock.install({ time: new Date("2027-01-01T09:50:00Z") });
  await page.setViewportSize({ width, height: 852 });
  await page.emulateMedia({ colorScheme: width >= 1000 ? "dark" : "light" });
  await page.addInitScript(() => {
    localStorage.setItem("dm_access_token", "home-classification-fixture");
    localStorage.setItem("dm_theme", "system");
  });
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
  return { card: page.getByRole("region", { name: "Classification proposal" }), confirmations: () => confirmations };
}

test("Chats renders assistant Markdown and retains the house review link", async ({ page }) => {
  const review = "/homes/33333333-3333-4333-8333-333333333333/manage?connection=44444444-4444-4444-8444-444444444444&entity=sensor.study&room=Study&kind=temperature";
  await openReview(page, 320, [
    "## Living room",
    "",
    "I found **two devices** and a `sensor.study`.",
    "",
    "- First sensor",
    "- Second sensor",
    "",
    "| Room | Type |",
    "| --- | --- |",
    "| Study | Temperature |",
    "",
    review,
    "",
    "[Unsafe](javascript:void%280%29) ![Remote image](https://example.test/remote.png)",
    "",
    "<div>Embedded HTML</div>",
  ].join("\n"));
  const answer = page.locator(".chat-answer");
  await expect(answer.getByRole("heading", { name: "Living room" })).toBeVisible();
  await expect(answer.locator("strong")).toHaveText("two devices");
  await expect(answer.locator("code")).toHaveText("sensor.study");
  await expect(answer.getByRole("listitem")).toHaveCount(2);
  await expect(answer.getByRole("table").getByRole("cell", { name: "Temperature" })).toBeVisible();
  await expect(answer.getByRole("link")).toHaveAttribute("href", review);
  await expect(answer.getByRole("img")).toHaveCount(0);
  await expect(answer.getByText("Embedded HTML")).toHaveCount(0);
});
