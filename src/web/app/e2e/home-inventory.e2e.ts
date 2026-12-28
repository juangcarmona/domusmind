import { expect, test } from "@playwright/test";

test("a home has its own searchable inventory and wine quantity", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const homeId = "33333333-3333-4333-8333-333333333333";
  const otherHomeId = "44444444-4444-4444-8444-444444444444";
  const locationId = "55555555-5555-4555-8555-555555555555";
  const assetId = "66666666-6666-4666-8666-666666666666";
  const root = `/api/families/${familyId}`;
  const location = { id: locationId, homeId, name: "Storage room", address: null };
  const otherLocation = { id: otherHomeId, homeId: otherHomeId, name: "Other attic", address: null };
  let created = false;
  let wine: Record<string, unknown> | undefined;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "home-inventory-fixture"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    const method = route.request().method();
    if (method === "POST" && path === root + "/asset-locations") {
      expect(route.request().postDataJSON()).toEqual({ name: location.name, homeId });
      created = true;
      await route.fulfill({ status: 201, json: location });
      return;
    }
    if (method === "POST" && path === root + "/assets") {
      const body = route.request().postDataJSON();
      expect(body).toMatchObject({ name: "Reserve", category: "Wine", locationId,
        storage: { placement: "Blue box", quantity: 12, vintage: 2019 } });
      wine = { ...body, id: assetId, familyId, status: "Active", revision: 1 };
      await route.fulfill({ status: 201, json: wine });
      return;
    }
    const responses: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Example household", primaryLanguageCode: "en" },
      [root + "/members"]: [{ memberId: userId, isCurrentUser: true, isManager: true, role: "Adult" }],
      [root + "/homes/directory"]: { canManage: true, homes: [
        { id: homeId, name: "Main home", status: "connected", connectionIds: [], rooms: [], hasCameras: false },
        { id: otherHomeId, name: "Other home", status: "disconnected", connectionIds: [], rooms: [], hasCameras: false },
      ] },
      [root + "/asset-locations"]: created ? [location, otherLocation] : [otherLocation],
      [root + "/assets/categories"]: ["Wine", "Equipment", "Other"],
      [root + "/assets"]: [
        { id: otherHomeId, familyId, name: "Other suitcases", category: "Equipment", status: "Active", revision: 1, locationId: otherLocation.id },
        ...(wine ? [wine] : []),
      ],
    };
    const response = responses[path];
    await route.fulfill(response === undefined ? { status: 404 } : { json: response });
  });

  await page.goto("/homes");
  await expect(page.getByRole("link", { name: "Main home", exact: true })).toBeVisible();
  await expect(page.getByRole("link", { name: "Other home", exact: true })).toBeVisible();
  await page.setViewportSize({ width: 393, height: 852 });
  await page.getByRole("link", { name: "Main home inventory" }).click();
  await expect(page.getByRole("heading", { name: "Main home inventory" })).toBeVisible();
  await expect(page.getByText("Other suitcases")).toHaveCount(0);
  await page.getByText("Add location", { exact: true }).click();
  await page.getByLabel("Location name").fill(location.name);
  await page.getByRole("button", { name: "Save location" }).click();
  await page.getByRole("link", { name: "Add asset" }).click();
  await page.getByLabel("Name", { exact: true }).fill("Reserve");
  await page.getByLabel("Category", { exact: true }).selectOption("Wine");
  await expect(page.getByLabel("Location", { exact: true })).toHaveValue(locationId);
  await page.getByLabel("Exact placement").fill("Blue box");
  await page.getByLabel("Bottles").fill("12");
  await page.getByLabel("Vintage", { exact: true }).fill("2019");
  await page.getByLabel("Winery or producer").fill("Sample winery");
  await page.getByRole("button", { name: "Save", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Reserve", exact: true })).toBeVisible();
  await page.getByRole("link", { name: "Back to Inventory" }).click();
  await page.locator("#assets-search").fill("2019");
  await expect(page.getByRole("link", { name: /Reserve.*Storage room.*Blue box.*12 bottles.*2019/ })).toBeVisible();
  await expect(page.getByText("Other suitcases")).toHaveCount(0);
  await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(393);
});
