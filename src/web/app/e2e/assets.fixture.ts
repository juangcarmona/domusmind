import { expect, type Page } from "@playwright/test";

const assetsEndpoint = "**/api/families/*/assets";

export async function exerciseHouseholdAssets(page: Page) {
  await page.getByRole("button", { name: "Open navigation" }).click();
  await page.getByRole("navigation", { name: "Mobile navigation" }).getByRole("link", { name: "My things" }).click();
  await expect(page.getByRole("heading", { name: "My things" })).toBeVisible();

  await page.getByRole("link", { name: "Add thing" }).click();
  await page.getByLabel("Name", { exact: true }).fill("Pilot home");
  await page.getByLabel("Category").selectOption("Property");
  let registerRequests = 0;
  let releaseFirstResponse: () => void = () => undefined;
  const firstResponseAllowed = new Promise<void>((resolve) => { releaseFirstResponse = resolve; });
  await page.route(assetsEndpoint, async (route) => {
    if (route.request().method() !== "POST") return route.continue();
    registerRequests++;
    const response = await route.fetch();
    await firstResponseAllowed;
    await route.fulfill({ response });
  });
  try {
    await page.getByRole("button", { name: "Save" }).dblclick();
    await expect(page.getByRole("button", { name: "Creating…" })).toBeDisabled();
  } finally {
    releaseFirstResponse();
  }
  await expect(page.getByRole("heading", { name: "Pilot home" })).toBeVisible();
  expect(registerRequests).toBe(1);
  await page.unroute(assetsEndpoint);

  await page.reload();
  await expect(page.getByRole("heading", { name: "Pilot home" })).toBeVisible();
  await expect(page.getByText("Home", { exact: true }).last()).toBeVisible();
  await page.getByRole("link", { name: "Back to My things" }).click();
  await page.getByRole("link", { name: "Add thing" }).click();

  // Save the vehicle on the server and lose only its response.
  await page.route(assetsEndpoint, async (route) => {
    if (route.request().method() !== "POST") return route.continue();
    const response = await route.fetch();
    expect(response.status()).toBe(201);
    await route.abort("connectionreset");
  });
  await page.getByLabel("Name", { exact: true }).fill("Pilot vehicle");
  await page.getByLabel("Category").selectOption("Vehicle");
  await page.getByText("Identification details", { exact: true }).click();
  await page.getByLabel("Model", { exact: true }).fill("Synthetic");
  await page.getByRole("button", { name: "Save" }).click();
  await expect(page.getByRole("alert")).toContainText("Saving could not be confirmed");
  await expect(page.getByRole("button", { name: "Save" })).toBeDisabled();
  await page.unroute(assetsEndpoint);
  await page.getByRole("link", { name: "Back to My things" }).click();
  await page.getByLabel("Search by name").fill("vehicle");
  await expect(page.getByRole("link", { name: "Pilot vehicle Vehicle" })).toHaveCount(1);
  await expect(page.getByRole("link", { name: "Pilot home Home" })).toHaveCount(0);
  await page.getByRole("link", { name: "Pilot vehicle Vehicle" }).click();
  await expect(page.getByRole("heading", { name: "Pilot vehicle" })).toBeVisible();
  await expect(page.getByText("Synthetic", { exact: true })).toBeVisible();
  expect(await page.locator("main").evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(true);
}

export async function exerciseHouseholdAssetLifecycle(owner: Page, member: Page) {
  await owner.setViewportSize({ width: 390, height: 844 });
  await member.setViewportSize({ width: 390, height: 844 });
  await owner.goto("/assets");
  const assetLink = owner.getByRole("link", { name: "Pilot vehicle Vehicle" });
  await assetLink.click();
  await expect(owner).toHaveURL(/\/assets\/[0-9a-f-]+$/);
  const path = new URL(owner.url()).pathname;
  await member.goto(path);

  await owner.getByRole("button", { name: "Edit thing" }).click();
  await member.getByRole("button", { name: "Edit thing" }).click();
  await owner.getByLabel("Name", { exact: true }).fill("Pilot car corrected");
  await owner.getByLabel("Serial number").fill("CAR-001");
  await member.getByLabel("Serial number").fill("STALE-SERIAL");

  let releaseResponse: () => void = () => undefined;
  const responseAllowed = new Promise<void>((resolve) => { releaseResponse = resolve; });
  let saves = 0;
  const endpoint = `**/api/families/*${path}`;
  await owner.route(endpoint, async (route) => {
    if (route.request().method() !== "PUT") return route.continue();
    saves++;
    const response = await route.fetch();
    await responseAllowed;
    await route.fulfill({ response });
  });
  try {
    await owner.getByRole("button", { name: "Save changes" }).dblclick();
    await expect(owner.getByRole("button", { name: "Save changes" })).toBeDisabled();
  } finally {
    releaseResponse();
  }
  await expect(owner.getByRole("status")).toHaveText("Changes saved.");
  await owner.unroute(endpoint);
  expect(saves).toBe(1);

  const [conflict] = await Promise.all([
    member.waitForResponse(response => response.request().method() === "PUT" && response.url().endsWith(path)),
    member.getByRole("button", { name: "Save changes" }).click(),
  ]);
  expect(conflict.status()).toBe(409);
  await expect(member.getByRole("alert")).toContainText("This thing changed");
  await expect(member.getByRole("heading", { name: "Pilot car corrected" })).toBeVisible();
  await expect(member.getByText("CAR-001", { exact: true })).toBeVisible();
  await expect(member.getByText("STALE-SERIAL", { exact: true })).toHaveCount(0);
  await expect(member.getByText("Synthetic", { exact: true })).toBeVisible();

  await member.getByRole("button", { name: "Edit thing" }).click();
  await expect(member.getByLabel("Name", { exact: true })).toHaveValue("Pilot car corrected");
  await member.getByLabel("Serial number").fill("CAR-002");
  await member.getByRole("button", { name: "Save changes" }).click();
  await expect(member.getByText("CAR-002", { exact: true })).toBeVisible();

  await member.getByRole("button", { name: "Archive thing" }).click();
  await expect(member.getByRole("status")).toHaveText("Thing archived.");
  await expect(member.getByRole("button", { name: "Edit thing" })).toHaveCount(0);
  await owner.reload();
  await expect(owner.getByText("Archived", { exact: true })).toBeVisible();
  await owner.getByRole("button", { name: "Restore thing" }).click();
  await expect(owner.getByRole("status")).toHaveText("Thing restored.");
  await expect(owner.getByRole("button", { name: "Edit thing" })).toBeVisible();
  await expect(owner.getByText("CAR-002", { exact: true })).toBeVisible();
  await expect(owner.getByText("Synthetic", { exact: true })).toBeVisible();
  expect(await owner.locator("main").evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(true);
}
