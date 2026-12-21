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
