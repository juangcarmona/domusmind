import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

for (const width of [320, 1440]) {
  test(`a manager moves devices in one house from its room cards at ${width}px`, async ({ page }) => {
    const familyId = "11111111-1111-4111-8111-111111111111";
    const userId = "22222222-2222-4222-8222-222222222222";
    const homeId = "33333333-3333-4333-8333-333333333333";
    const otherId = "44444444-4444-4444-8444-444444444444";
    const path = `/api/families/${familyId}/homes`;
    const sensor = "sensor.living_room_temperature_with_a_long_zigbee_registry_identifier";
    const camera = "camera.living_room";
    const devices = [
      { entityId: sensor, kind: "temperature", securityDevice: false },
      { entityId: camera, kind: "camera", securityDevice: true },
    ].map(device => ({ ...device, room: "Living room", classified: true, reason: null, canEditClassificationInBatch: true }));
    const homes = [{ id: homeId, name: "Aldeaclara" }, { id: otherId, name: "Puertoluna" }];
    let writes = 0;
    const replies: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Manager", isCurrentUser: true, isManager: true, role: "Adult" }],
      [`${path}/directory`]: { canManage: true, homes: homes.map(home => ({
        ...home, status: "connected", connectionIds: [home.id], rooms: [], hasCameras: false,
      })) },
    };
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ colorScheme: width >= 1000 ? "dark" : "light" });
    await page.addInitScript(() => {
      localStorage.setItem("dm_access_token", "room-batch-fixture");
      localStorage.setItem("dm_theme", "system");
    });
    await page.route(url => url.pathname.startsWith("/api/"), async route => {
      const current = new URL(route.request().url()).pathname;
      if (current === path + "/") {
        await route.fulfill({ json: { homes: homes.map(home => ({
          ...home, homeId: home.id, revision: 3 + writes, openedToFamily: true,
          entities: home.id === homeId ? [
            ...devices, { ...devices[0], entityId: "sensor.study", room: "Study" },
            { ...devices[0], entityId: "sensor.unassigned", room: null, kind: null },
          ] : [{ ...devices[0], entityId: "sensor.puertoluna" }],
        })) } });
        return;
      }
      if (route.request().method() === "PUT") {
        expect(current).toBe(`${path}/${homeId}/entities/classification`);
        expect(route.request().postDataJSON()).toEqual({ entityIds: [sensor, camera], room: "Dining room", expectedRevision: 3 });
        devices.forEach(device => { device.room = "Dining room"; });
        writes++;
        await route.fulfill({ status: 204 });
        return;
      }
      const body = replies[current];
      await route.fulfill(body === undefined ? { status: 404 } : { json: body });
    });

    await page.goto("/homes");
    await page.getByRole("link", { name: "Aldeaclara", exact: true }).click();
    const rooms = page.getByRole("region", { name: "Rooms" });
    await rooms.locator("summary").filter({ hasText: "Living room" }).click();
    await expect(rooms.getByText(sensor, { exact: true })).toBeVisible();
    await expect(rooms.locator("summary").filter({ hasText: "Study" })).toBeVisible();
    await expect(rooms.locator("summary").filter({ hasText: "No room" })).toBeVisible();
    await expect(page.getByText("sensor.puertoluna")).toHaveCount(0);
    await rooms.getByRole("button", { name: "Select devices in Living room" }).click();
    await expect(rooms.getByText("2 devices selected")).toBeVisible();
    await expect(rooms.getByLabel("New type")).toBeDisabled();
    await rooms.getByLabel("New room").fill("Dining room");
    // The button fades in when it becomes available; its contrast is measured once it has finished.
    await expect(rooms.getByRole("button", { name: "Save 2 devices" })).toHaveCSS("opacity", "1");
    const a11y = await new AxeBuilder({ page }).include(".home-devices")
      .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]).analyze();
    expect(a11y.violations).toEqual([]);
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
    expect(writes).toBe(0);
    await rooms.getByRole("button", { name: "Save 2 devices" }).click();
    await expect(rooms.getByRole("status")).toHaveText("2 devices updated.");
    const diningRoom = rooms.locator("details").filter({ has: page.locator("summary").filter({ hasText: "Dining room" }) });
    await diningRoom.locator("summary").click();
    await expect(diningRoom.getByText("temperature", { exact: true })).toBeVisible();
    await expect(diningRoom.getByText("camera", { exact: true })).toBeVisible();
    expect(writes).toBe(1);
  });
}
