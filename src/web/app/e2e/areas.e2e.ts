import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, type HouseholdSession } from "./household-session.fixture";

// What a person sees of Areas. Each test checks one Structured Behaviour of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/Responsibilities/Behaviours.
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const row = (page: Page, name: string) => page.locator(".area-list-row").filter({ hasText: name });
const panel = (page: Page) => page.locator(".area-inspector-content").filter({ visible: true });
const pick = (page: Page) => page.getByRole("searchbox", { name: "Search by area or person" });

async function person(home: HouseholdSession, name: string, role = "Adult") {
  return (await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, { name, role })).memberId;
}
async function area(home: HouseholdSession, name: string, primaryOwnerId?: string, secondaryOwnerIds: string[] = []) {
  return (await home.send<{ responsibilityDomainId: string }>("POST", "/api/responsibility-domains",
    { familyId: home.familyId, name, primaryOwnerId, secondaryOwnerIds })).responsibilityDomainId;
}

test("the Areas without an Owner come first, then the ones without Support, and a gap is visible", async ({ page }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  const [marta, luis] = [await person(home, `Marta ${tag}`), await person(home, `Luis ${tag}`)];
  await area(home, `Admin ${tag}`, marta, [luis]);
  await area(home, `Books ${tag}`, marta);
  await area(home, `Zoo ${tag}`);

  await page.goto("/areas");
  await pick(page).fill(tag);

  await expect(page.locator(".area-list-row .area-row-name")).toHaveText([`Zoo ${tag}`, `Books ${tag}`, `Admin ${tag}`]);
  await expect(row(page, `Zoo ${tag}`)).toContainText("Needs owner");
  await expect(row(page, `Books ${tag}`)).not.toContainText("Needs owner");
});

test("a person finds Areas by their name, their Owner or their Support, and filters them", async ({ page }) => {
  const home = await openHousehold(page);
  const [marta, luis] = [unique("Marta"), unique("Luis")];
  const [owner, support] = [await person(home, marta), await person(home, luis)];
  const [owned, free] = [unique("Garden"), unique("Car")];
  await area(home, owned, owner, [support]);
  await area(home, free);
  await page.goto("/areas");

  for (const text of [owned, marta, luis]) {
    await pick(page).fill(text);
    await expect(page.locator(".area-list-row .area-row-name")).toHaveText([owned]);
  }
  await pick(page).fill("");
  await page.getByRole("tab", { name: "Unowned" }).click();
  await expect(row(page, free)).toBeVisible();
  await expect(row(page, owned)).toHaveCount(0);
});

test("a person creates an Area with an Owner, changes who looks after it, and a pet is not offered", async ({ page }) => {
  const home = await openHousehold(page);
  const [marta, luis, toby] = [unique("Marta"), unique("Luis"), unique("Toby")];
  await person(home, marta);
  await person(home, luis);
  await person(home, toby, "Pet");
  const name = unique("School");
  await area(home, unique("Food"));
  await page.goto("/areas");

  await page.getByRole("button", { name: /New area/ }).first().click();
  await page.locator("#area-name-input").fill(name);
  await expect(page.locator("#area-owner-input option", { hasText: toby })).toHaveCount(0);
  await page.locator("#area-owner-input").selectOption({ label: marta });
  await page.getByRole("button", { name: "Create", exact: true }).click();
  await expect(row(page, name)).toContainText(marta);

  await row(page, name).click();
  await panel(page).getByRole("combobox", { name: "Add supporter…" }).selectOption({ label: luis });
  await expect(row(page, name)).toContainText(luis);
  await panel(page).getByRole("button", { name: "Change owner" }).click();
  await panel(page).getByRole("combobox", { name: "Owner" }).selectOption({ label: luis });
  await expect(row(page, name).locator(".area-row-owner")).toHaveText(luis);
  await expect(row(page, name).locator(".area-row-supporters")).toHaveCount(0);
});

test("an Area shows its work and its lists, and new work starts in it with its Owner", async ({ page }) => {
  const home = await openHousehold(page);
  const marta = unique("Marta");
  const owner = await person(home, marta);
  const name = unique("Garden");
  const areaId = await area(home, name, owner);
  const [task, list] = [unique("Prune the roses"), unique("Seeds")];
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title: task, areaId });
  await home.send("POST", "/api/shared-lists", { familyId: home.familyId, name: list, areaId });
  await page.goto("/areas");

  await expect(row(page, name).locator(".area-row-count-badge--task")).toHaveText("1T");
  await row(page, name).click();
  await expect(panel(page).getByText(task)).toBeVisible();
  await panel(page).getByRole("button", { name: "+ Task" }).click();
  await expect(page.locator("#task-form-area")).toHaveValue(areaId);
  await expect(page.locator("#task-form-assignee")).toHaveValue(owner);
  await page.getByRole("button", { name: "Cancel", exact: true }).click();
  await panel(page).getByRole("link", { name: list }).click();
  await expect(page).toHaveURL(/\/lists\//);
});

test("an Area changes its colour from its detail", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Food");
  await area(home, name);
  await page.goto("/areas");
  await row(page, name).click();
  await panel(page).getByRole("button", { name: "Change color" }).click();
  const swatch = panel(page).locator(".area-color-swatch").nth(2);
  const color = await swatch.evaluate((element) => getComputedStyle(element).backgroundColor);
  await swatch.click();
  await expect(row(page, name).locator(".area-row-dot")).toHaveCSS("background-color", color);
});

for (const [device, size] of Object.entries({ desktop: { width: 1280, height: 800 }, phone: { width: 390, height: 844 } })) {
  test(`on a ${device} an archived Area is read-only and comes back when it is restored`, async ({ page }) => {
    await page.setViewportSize(size);
    const home = await openHousehold(page);
    const marta = unique("Marta");
    const name = unique("Garden");
    await area(home, name, await person(home, marta));
    await page.goto("/areas");
    await row(page, name).click();
    page.once("dialog", (dialog) => void dialog.accept());
    await page.getByRole("button", { name: "Archive area" }).filter({ visible: true }).click();
    await expect(row(page, name)).toHaveCount(0);

    await page.getByRole("button", { name: "Archived", exact: true }).click();
    await row(page, name).click();
    await expect(panel(page)).toContainText("This area is archived and read-only.");
    await expect(panel(page).getByRole("button")).toHaveText(["Restore area"]);
    await panel(page).getByRole("button", { name: "Restore area" }).click();

    await expect(row(page, name)).toContainText(marta);
    await expect(panel(page).getByRole("button", { name: "Change owner" })).toBeVisible();
  });
}
