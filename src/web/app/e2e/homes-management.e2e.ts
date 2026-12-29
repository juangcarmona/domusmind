import { expect, test } from "@playwright/test";

test("a household manager opens, classifies, restricts and closes one home", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const homeId = "33333333-3333-4333-8333-333333333333";
  const otherId = "44444444-4444-4444-8444-444444444444";
  const path = `/api/families/${familyId}/homes`;
  const deviceId = "sensor.study_temperature";
  let revision = 2;
  let disclosureRevision = "first";
  let updateWasStale = false;
  const fingerprint = "b".repeat(64);
  let roomSaves = 0;
  const device = {
    entityId: deviceId, room: "", kind: "", classified: false, restricted: false, securityDevice: false,
    readable: false, readableWhenOpened: false, reason: "Unclassified",
  };
  const light = {
    entityId: "light.study", room: "Study", kind: "light", classified: true, restricted: false, securityDevice: false,
    readable: false, readableWhenOpened: true, reason: null,
    actions: [{ verb: "TurnOn", available: false, reason: "Action service unavailable" }],
  };
  const excluded = { ...device, entityId: "sensor.other_source", restricted: true };
  const diagnostic = { ...device, entityId: "sensor.hall_motion_battery" };
  const group = ["sensor.west_one", "sensor.west_two", "sensor.east"].map(entityId =>
    ({ ...device, entityId, canBatchClassify: true }));
  const home = { id: homeId, homeId, name: "Main home", openedToFamily: false, disclosureCurrent: false, entities: [device], revision };
  const otherHome = { id: otherId, homeId: otherId, name: "Second home", openedToFamily: false, entities: [], revision: 1 };

  await page.addInitScript(() => localStorage.setItem("dm_access_token", "homes-browser-fixture"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Manager", isCurrentUser: true, isManager: true, role: "Adult" }],
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const url = new URL(route.request().url()).pathname;
    if (url === "/api/operation/homes" || url === "/api/operation/homes/registrable") { await route.fulfill({ status: 403 }); return; }
    const method = route.request().method();
    if (url === `${path}/${homeId}/area-preview` && method === "GET") {
      expect(new URL(route.request().url()).searchParams.get("expectedRevision")).toBe(String(revision));
      await route.fulfill({ json: { revision, available: true, assignments: [
        { entityId: "sensor.west_one", area: "West room" }, { entityId: "sensor.west_two", area: "West room" },
        { entityId: "sensor.retired", area: "West room" },
        { entityId: "sensor.east", area: "East room", canSaveRoom: roomSaves === 0,
          display: { entityName: "Temperature", deviceName: "East radiator sensor" } },
      ], unmatched: [], fingerprint: roomSaves === 0 ? fingerprint : null } });
      return;
    }
    if (url === path + "/directory" && method === "GET") {
      await route.fulfill({ json: { canManage: true, homes: [
        { id: homeId, name: home.name, status: home.openedToFamily ? "connected" : "closed",
          connectionIds: [homeId], rooms: home.openedToFamily ? [{ name: "Study", deviceCount: 1 }] : [], hasCameras: home.openedToFamily },
        { id: otherId, name: otherHome.name, status: "disconnected", connectionIds: [otherId], rooms: [], hasCameras: false },
      ] } });
      return;
    }
    if (url === path + "/cameras") {
      await route.fulfill({ json: [
        { connectionId: homeId, home: home.name, room: "Study", entityId: "camera.study" },
        { connectionId: otherId, home: otherHome.name, room: "Patio", entityId: "camera.patio" },
      ] });
      return;
    }
    if (url === path + "/" && method === "GET") {
      await route.fulfill({ json: {
        disclosure: { revision: disclosureRevision, statements: ["Images and answers sent to Telegram stay there."] },
        homes: [{ ...home, revision, entities: [{ ...device, readable: home.openedToFamily && device.readableWhenOpened }, light, ...group, excluded, diagnostic] }, otherHome],
      } });
      return;
    }
    if (url === `${path}/${homeId}/open` && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({ disclosureRevision });
      home.openedToFamily = true;
      home.disclosureCurrent = true;
    } else if (url === `${path}/${homeId}/entities/${deviceId}/classification` && method === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ room: "Study", kind: "temperature", securityDevice: false, expectedRevision: revision });
      if (!updateWasStale) {
        updateWasStale = true;
        revision++;
        await route.fulfill({ status: 409, json: { code: "home_revision_changed" } });
        return;
      }
      Object.assign(device, { room: "Study", kind: "temperature", classified: true, readableWhenOpened: true, reason: null });
    } else if (url === `${path}/${homeId}/entities/${deviceId}/restriction` && method === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ restricted: true, expectedRevision: revision });
      Object.assign(device, { restricted: true, readableWhenOpened: false, reason: "Restricted" });
    } else if (url === `${path}/${homeId}/entities/classification` && method === "PUT") {
      expect(route.request().postDataJSON()).toEqual({
        entityIds: ["sensor.west_one", "sensor.west_two"], room: "West room", kind: "temperature", expectedRevision: revision,
      });
      for (const entity of group.filter(entry => entry.entityId.includes("west")))
        Object.assign(entity, { room: "West room", kind: "temperature", classified: true, canBatchClassify: false, reason: null });
    } else if (url === `${path}/${homeId}/suggested-rooms` && method === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ expectedRevision: revision, fingerprint });
      roomSaves++;
      Object.assign(group.find(entity => entity.entityId === "sensor.east")!, { room: "East room" });
    } else if (url === `${path}/${homeId}/close` && method === "POST") {
      home.openedToFamily = false;
    } else {
      const body = replies[url];
      await route.fulfill(body === undefined ? { status: 404 } : { json: body });
      return;
    }
    revision++;
    await route.fulfill({ status: 204 });
  });

  await page.goto("/homes");
  await expect(page.getByRole("link", { name: "Main home", exact: true })).toBeVisible();
  await expect(page.getByRole("link", { name: "Second home", exact: true })).toBeVisible();
  await page.setViewportSize({ width: 393, height: 852 });
  await page.getByRole("link", { name: "Second home", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`/homes/${otherId}$`));
  await expect(page.getByRole("heading", { name: "Second home", level: 1 })).toBeVisible();
  await expect(page.getByText("Home Assistant connection is ready", { exact: false })).toBeVisible();
  await page.getByRole("navigation", { name: "Homes navigation" }).getByRole("link", { name: "Homes" }).click();
  await page.getByRole("link", { name: "Main home", exact: true }).click();
  await page.getByRole("link", { name: "Manage home" }).click();
  await expect(page.getByRole("heading", { name: "Main home", level: 1 })).toBeVisible();
  const main = page.getByRole("article", { name: "Main home" });
  await expect(page.getByRole("article", { name: "Second home" })).toHaveCount(0);
  await expect(page.getByRole("region", { name: "Home Assistant connections" })).toHaveCount(0);
  await page.goto(`/homes/${homeId}/manage?connection=${homeId}&entity=${deviceId}&room=Study&kind=temperature`);
  const proposal = main.getByRole("region", { name: "Proposed classification" });
  await expect(proposal.getByLabel("Room", { exact: true })).toHaveValue("Study");
  await expect(proposal.getByLabel("Type", { exact: true })).toHaveValue("temperature");
  await expect(proposal.getByRole("button", { name: "Save classification" })).toBeVisible();
  expect(device.classified).toBe(false);
  await page.goto(`/homes/${homeId}/manage`);
  await main.getByRole("button", { name: "Open to the household" }).click();
  await expect(main.getByText("Images and answers sent to Telegram stay there.")).toBeVisible();
  await expect(main.getByRole("button", { name: "Confirm opening" })).toBeDisabled();
  await main.getByRole("checkbox", { name: "I have read the access and privacy terms." }).check();
  await main.getByRole("button", { name: "Confirm opening" }).click();
  await expect(main.getByText("Open to the household", { exact: true })).toBeVisible();
  await page.getByRole("navigation", { name: "Homes navigation" }).getByRole("link", { name: home.name }).click();
  await expect(page.getByRole("heading", { name: "Rooms" })).toBeVisible();
  await expect(page.getByRole("option", { name: "Main home · Study" })).toHaveCount(1);
  await expect(page.getByRole("option", { name: "Second home · Patio" })).toHaveCount(0);
  await page.getByRole("link", { name: "Manage home" }).click();
  await main.getByText("light.study", { exact: true }).click();
  await expect(main.getByRole("list", { name: "Device actions" })).toContainText("Action service awaits verification");
  await main.getByText("light.study", { exact: true }).click();

  const inventory = main.locator("details.home-unassigned").filter({ has: page.getByText(/^Connection inventory · /) });
  const restrictedInventory = main.locator("details.home-unassigned").filter({ has: page.getByText("Restricted discoveries · 1", { exact: true }) });
  const sensor = main.locator("details.home-entity").filter({ hasText: deviceId });
  await expect(sensor.getByText(deviceId, { exact: true })).toBeHidden();
  await inventory.getByText("Connection inventory · 4 without a room", { exact: true }).click();
  await expect(inventory.getByText(deviceId, { exact: true })).toBeVisible();
  await expect(inventory.getByText(excluded.entityId, { exact: true })).toHaveCount(0);
  await expect(restrictedInventory.getByText(excluded.entityId, { exact: true })).toBeHidden();
  await restrictedInventory.getByText("Restricted discoveries · 1", { exact: true }).click();
  await expect(restrictedInventory.getByText(excluded.entityId, { exact: true })).toBeVisible();
  const technical = main.locator("details.home-unassigned").filter({ has: page.getByText("Technical entities · 1", { exact: true }) });
  await expect(inventory.getByText(diagnostic.entityId, { exact: true })).toHaveCount(0);
  await technical.getByText("Technical entities · 1", { exact: true }).click();
  await expect(technical.getByText(diagnostic.entityId, { exact: true })).toBeVisible();
  await expect(main.getByText("Study temperature", { exact: true })).toBeVisible();
  await main.getByLabel("Search devices").fill("west");
  const results = main.getByRole("region", { name: "Search results" });
  await expect(results.getByText("sensor.west_one", { exact: true })).toBeVisible();
  await expect(results.getByText(deviceId, { exact: true })).toHaveCount(0);
  await main.getByLabel("Search devices").fill("");
  await expect(results).toHaveCount(0);
  await expect(technical.getByText(diagnostic.entityId, { exact: true })).toBeVisible();
  async function classify() {
    await sensor.getByText(deviceId, { exact: true }).click();
    await expect(sensor.getByLabel("Type", { exact: true })).toHaveValue("sensor");
    await sensor.getByLabel("Room", { exact: true }).fill("Study");
    await sensor.getByLabel("Type", { exact: true }).fill("temperature");
    await sensor.getByRole("button", { name: "Save classification" }).click();
  }
  await classify();
  await expect(main.getByRole("alert")).toHaveText("The home changed. Review the current settings and try again.");
  await expect(sensor.getByLabel("Room", { exact: true })).toBeHidden();
  await classify();
  await expect(sensor.getByText("Readable", { exact: true })).toBeVisible();
  await expect(inventory.getByText(deviceId, { exact: true })).toHaveCount(0);
  await sensor.getByText(deviceId, { exact: true }).click();
  await sensor.getByRole("button", { name: "Restrict", exact: true }).click();
  await sensor.getByRole("button", { name: "Confirm restriction" }).click();
  await expect(sensor.getByText("Restricted", { exact: true })).toBeVisible();

  await main.getByText("Classify multiple devices", { exact: true }).click();
  const batch = main.locator("details").filter({ hasText: "Classify multiple devices" });
  await batch.getByLabel("Filter by entity ID").fill("east");
  await batch.getByRole("button", { name: "Select matching devices" }).click();
  await batch.getByRole("button", { name: "Find rooms in Home Assistant" }).click();
  await batch.getByRole("button", { name: "West room · Select 2 devices" }).click();
  await expect(batch.getByLabel("Room", { exact: true })).toHaveValue("West room");
  await expect(batch.getByRole("checkbox", { name: "sensor.east" })).not.toBeChecked();
  await batch.getByLabel("Type", { exact: true }).fill("temperature");
  await batch.getByRole("button", { name: "Classify 2 devices" }).click();
  await expect(batch.getByRole("button", { name: "Clear selection" })).toBeDisabled();

  await batch.getByRole("button", { name: "Find rooms in Home Assistant" }).click();
  await batch.getByRole("button", { name: "Save suggested rooms" }).click();
  const review = batch.getByRole("list", { name: "Rooms to save" });
  await expect(review).toContainText("East room");
  await review.getByText("East room · 1 device", { exact: true }).click();
  await expect(review.getByText("East radiator sensor · Temperature", { exact: true })).toBeVisible();
  await expect(review.getByText("sensor.east", { exact: true })).toBeVisible();
  expect(roomSaves).toBe(0);
  await batch.getByRole("button", { name: "Confirm room assignments" }).click();
  await expect.poll(() => roomSaves).toBe(1);
  const east = main.locator("details.home-entity").filter({ has: page.locator("summary").getByText("sensor.east", { exact: true }) });
  await expect(east.getByText("East room", { exact: true })).toBeVisible();
  await expect(east.getByText("Needs classification", { exact: true })).toBeVisible();

  disclosureRevision = "updated-camera-disclosure";
  home.disclosureCurrent = false;
  await page.reload();
  await main.getByRole("button", { name: "Review updated access" }).click();
  await expect(main.getByRole("button", { name: "Accept updated access" })).toBeDisabled();
  await main.getByRole("checkbox", { name: "I have read the access and privacy terms." }).check();
  await main.getByRole("button", { name: "Accept updated access" }).click();
  await expect(main.getByRole("button", { name: "Review updated access" })).toHaveCount(0);

  await main.getByRole("button", { name: "Close access" }).click();
  await main.getByRole("button", { name: "Confirm closing" }).click();
  await expect(main.getByText("Household access closed")).toBeVisible();
});

test("the operator discovers and verifies an entity before giving the household access", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const id = "33333333-3333-4333-8333-333333333333";
  const root = "/api/operation/homes";
  const operations: string[] = [];
  let registered = false;
  let opened = false;
  let classified = false;
  const discoveredId = "sensor.study_temperature";
  const cameraId = "camera.study";
  const connection = {
    id, homeId: "99999999-9999-4999-8999-999999999999", name: "Second home",
    configured: true, enabled: false, assignedFamilyId: null as string | null, revision: 1,
    readState: { authorized: false, verified: false, observedDefinitionHash: "home-assistant-rest-state-v1",
      reviewedDefinitionHash: null as string | null },
    camera: { authorized: false, verified: false, observedDefinitionHash: "home-assistant-rest-camera-v1",
      reviewedDefinitionHash: null as string | null },
    catalogue: { authorized: false, verified: false, observedDefinitionHash: "home-assistant-rest-catalogue-v1",
      reviewedDefinitionHash: null as string | null },
  };
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "homes-operator-fixture"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Operator", isCurrentUser: true, isManager: true, role: "Adult" }],
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    const method = route.request().method();
    if (path === root + "/registrable" && method === "GET") {
      await route.fulfill({ json: registered ? [] : [{ id, label: "Staged connection" }] });
      return;
    }
    if (path === root && method === "GET") {
      await route.fulfill({ json: registered ? [connection] : [] });
      return;
    }
    const householdRoot = `/api/families/${familyId}/homes`;
    if (path === `${householdRoot}/${id}/open` && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({ disclosureRevision: "current" });
      opened = true;
      operations.push("open");
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === `${householdRoot}/${id}/entities/${discoveredId}/classification` && method === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ room: "Study", kind: "temperature", securityDevice: false, expectedRevision: connection.revision });
      classified = true;
      operations.push("classify");
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === householdRoot + "/directory") {
      await route.fulfill({ json: { canManage: true, homes: connection.assignedFamilyId ? [
        { id: connection.homeId, name: connection.name, status: opened ? "connected" : connection.enabled ? "closed" : "setup",
          connectionIds: [id], rooms: [], hasCameras: false },
      ] : [] } });
      return;
    }
    if (path === `${householdRoot}/`) {
      await route.fulfill({ json: {
        disclosure: { revision: "current", statements: ["State readings become visible to household members."] },
        homes: connection.assignedFamilyId ? [{ ...connection, openedToFamily: opened, entities: [
          { entityId: discoveredId, room: classified ? "Study" : null, kind: classified ? "temperature" : null,
            reason: classified ? null : "Unclassified", classified, restricted: false, securityDevice: false,
            readable: opened && classified, readableWhenOpened: classified },
        ] }] : [],
      } });
      return;
    }
    if (path === root && method === "POST") {
      expect(route.request().postDataJSON()).toEqual({ connectionId: id, homeId: expect.any(String), name: connection.name });
      registered = true;
      operations.push("register");
      await route.fulfill({ status: 201, json: { id } });
      return;
    }
    if (path.startsWith(`${root}/${id}/`)) {
      const action = path.slice(root.length + id.length + 2);
      if (action === "compatible-services") {
        expect(method).toBe("GET");
        expect(new URL(route.request().url()).searchParams.get("expectedRevision")).toBe(String(connection.revision));
        operations.push(action);
        await route.fulfill({ json: { available: true, services: ["light.turn_on"] } });
        return;
      }
      const body = route.request().postDataJSON();
      operations.push(action);
      if (action === "catalogue/review") {
        expect(body).toEqual({ observedDefinitionHash: connection.catalogue.observedDefinitionHash, expectedRevision: connection.revision });
        connection.catalogue.authorized = true;
        connection.catalogue.reviewedDefinitionHash = connection.catalogue.observedDefinitionHash;
      } else if (action === "catalogue/discover") {
        expect(connection.catalogue.authorized).toBe(true);
        expect(connection.enabled).toBe(false);
        expect(body).toEqual({ expectedRevision: connection.revision });
        connection.catalogue.verified = true;
        connection.revision++;
        await route.fulfill({ json: { verified: true, entityIds: [discoveredId, cameraId] } });
        return;
      } else if (action === "read-state/review") {
        expect(body).toEqual({ observedDefinitionHash: connection.readState.observedDefinitionHash, expectedRevision: connection.revision });
        connection.readState.authorized = true;
        connection.readState.reviewedDefinitionHash = connection.readState.observedDefinitionHash;
      } else if (action === "read-state/verify") {
        expect(body).toEqual({ entityId: discoveredId, expectedRevision: connection.revision });
        connection.readState.verified = true;
      } else if (action === "camera/review") {
        expect(body).toEqual({ observedDefinitionHash: connection.camera.observedDefinitionHash, expectedRevision: connection.revision });
        connection.camera.authorized = true;
        connection.camera.reviewedDefinitionHash = connection.camera.observedDefinitionHash;
      } else if (action === "camera/verify") {
        expect(body).toEqual({ entityId: cameraId, expectedRevision: connection.revision });
        connection.camera.verified = true;
      } else if (action === "enabled") {
        expect(body).toEqual({ enabled: true, expectedRevision: connection.revision });
        connection.enabled = true;
      } else if (action === "assignment") {
        expect(body).toEqual({ familyId });
        connection.assignedFamilyId = familyId;
      }
      connection.revision++;
      await route.fulfill(action.endsWith("/verify") ? { json: { verified: true } } : { status: 204 });
      return;
    }
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/settings?tab=homes");
  await page.locator("summary").filter({ hasText: "Register a connection" }).click();
  await page.getByLabel("Configured connection").selectOption({ label: "Staged connection" });
  await page.getByLabel("Home name").fill(connection.name);
  await page.getByRole("button", { name: "Register a connection" }).click();
  const operatorPanel = page.getByRole("region", { name: "Home Assistant connections" });
  await expect(operatorPanel.getByText("No connections are ready to register.", { exact: false })).toBeVisible();
  await expect(operatorPanel.getByLabel("Configured connection")).toHaveCount(0);
  await operatorPanel.getByText(connection.name, { exact: true }).click();
  await expect(operatorPanel.getByRole("button", { name: "Enable connection" })).toBeHidden();
  await expect(operatorPanel.getByRole("button", { name: "Discover entities" })).toBeHidden();
  await expect(operatorPanel.getByRole("button", { name: "Assign to this household" })).toBeHidden();
  await expect(operatorPanel.getByRole("button", { name: "Review state reading" })).toBeHidden();
  await operatorPanel.getByText("Cameras and services", { exact: true }).click();
  await operatorPanel.getByRole("button", { name: "Check Home Assistant services" }).click();
  await expect(operatorPanel.getByText("light.turn_on", { exact: true })).toBeVisible();
  await expect(operatorPanel.getByText("Advertised services.", { exact: false })).toBeVisible();
  await expect(operatorPanel.getByRole("button", { name: "Enable connection" })).toBeHidden();
  await operatorPanel.getByRole("button", { name: "Review entity discovery" }).click();
  await operatorPanel.getByRole("button", { name: "Authorize entity discovery" }).click();
  await operatorPanel.getByRole("button", { name: "Discover entities" }).click();
  await expect(operatorPanel.getByLabel("Discovered entity to verify")).toBeHidden();
  await operatorPanel.getByRole("button", { name: "Review state reading" }).click();
  await operatorPanel.getByRole("button", { name: "Authorize this state read" }).click();
  await expect(operatorPanel.getByLabel("Discovered entity to verify")).toHaveValue(discoveredId);
  await operatorPanel.getByRole("button", { name: "Verify reading" }).click();
  await operatorPanel.getByRole("button", { name: "Verify this entity" }).click();
  await expect(operatorPanel.getByRole("button", { name: "Enable connection" })).toBeHidden();
  await operatorPanel.getByRole("button", { name: "Assign to this household" }).click();
  await operatorPanel.getByRole("button", { name: "Confirm assignment" }).click();
  await operatorPanel.getByRole("button", { name: "Enable connection" }).click();
  await operatorPanel.getByRole("button", { name: "Confirm enabling" }).click();
  const householdHome = page.getByRole("article", { name: connection.name });
  await operatorPanel.getByRole("link", { name: "Open this home to the household" }).click();
  await expect(page).toHaveURL(new RegExp(`/homes/${connection.homeId}/manage$`));
  await householdHome.getByRole("button", { name: "Open to the household" }).click();
  await householdHome.getByRole("checkbox", { name: "I have read the access and privacy terms." }).check();
  await householdHome.getByRole("button", { name: "Confirm opening" }).click();
  await householdHome.locator("details.home-unassigned > summary").click();
  const sensor = householdHome.locator("details.home-entity").filter({ hasText: discoveredId });
  await sensor.getByText(discoveredId, { exact: true }).click();
  await sensor.getByLabel("Room", { exact: true }).fill("Study");
  await sensor.getByLabel("Type", { exact: true }).fill("temperature");
  await sensor.getByRole("button", { name: "Save classification" }).click();
  await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(393);
  await page.goto("/settings?tab=homes");
  await operatorPanel.getByText(connection.name, { exact: true }).click();
  await expect(operatorPanel.getByRole("link", { name: "Manage household access" })).toBeVisible();
  await operatorPanel.getByText("Cameras and services", { exact: true }).click();
  await operatorPanel.getByRole("button", { name: "Review camera snapshots" }).click();
  await operatorPanel.getByRole("button", { name: "Authorize camera snapshots" }).click();
  await operatorPanel.getByLabel("Camera to verify").fill(cameraId);
  await operatorPanel.getByRole("button", { name: "Verify snapshot" }).click();
  await operatorPanel.getByRole("button", { name: "Verify this camera" }).click();
  await expect.poll(() => connection.camera.verified).toBe(true);
  expect(operations).toEqual(["register", "compatible-services", "catalogue/review", "catalogue/discover", "read-state/review", "read-state/verify",
    "assignment", "enabled", "open", "classify", "camera/review", "camera/verify"]);
});

test("Chats shows only the requested camera image and clears it when the panel closes", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const connectionId = "33333333-3333-4333-8333-333333333333";
  const base = `/api/families/${familyId}/homes`;
  const studio = "camera.study";
  const patio = "camera.patio";
  const image = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZsAAAAASUVORK5CYII=", "base64");
  const requested: string[] = [];
  let visible = true;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "camera-browser-fixture"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Member", isCurrentUser: true, role: "Adult" }],
    "/api/agent-conversations": [],
    "/api/agents": [{ id: "owl", enabled: true, tools: [], delegates: [] }],
    "/api/chats": [],
    "/api/home/action-offers/": [],
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === base + "/cameras") {
      expect(route.request().method()).toBe("GET");
      await route.fulfill({ json: visible ? [
        { connectionId, home: "Test home", entityId: studio, room: "Study" },
        { connectionId, home: "Test home", entityId: patio, room: "Patio" },
      ] : [] });
      return;
    }
    if (path === `${base}/${connectionId}/cameras/${patio}/snapshot`) {
      expect(route.request().method()).toBe("POST");
      requested.push(patio);
      await route.fulfill({ body: image, contentType: "image/png", headers: { "Cache-Control": "no-store" } });
      return;
    }
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/chats");
  await page.getByRole("button", { name: "Cameras" }).click();
  await expect(page.getByRole("button", { name: "Show snapshot" })).toBeDisabled();
  await page.getByLabel("Camera", { exact: true }).selectOption(`${connectionId}/${patio}`);
  expect(requested).toEqual([]);
  await page.getByRole("button", { name: "Show snapshot" }).click();
  const photograph = page.getByRole("img", { name: "Camera snapshot from Test home · Patio" });
  await expect(photograph).toBeVisible();
  expect(requested).toEqual([patio]);
  await page.getByRole("button", { name: "Back to chat" }).click();
  await expect(photograph).toHaveCount(0);
  visible = false;
  await page.getByRole("button", { name: "Cameras" }).click();
  await expect(page.getByText("There are no cameras available to you.")).toBeVisible();
  expect(requested).toEqual([patio]);
});
