import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, signInAs, type HouseholdSession } from "./household-session.fixture";

// What a person sees of the household and its people. Each test checks one or more Structured Behaviours of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/Family/Behaviours.
const people = "/family-settings?tab=people";
const card = (page: Page, name: string) => page.locator(".item-card").filter({ hasText: name });
const panel = (page: Page, name: string) => page.getByRole("dialog", { name });
const modal = (page: Page) => page.locator(".modal");

async function person(home: HouseholdSession, name: string, role = "Adult", isManager = false) {
  return (await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, { name, role, isManager })).memberId;
}

test("a manager adds a person and a pet, and offers access only to the person", async ({ page }) => {
  await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  const [lucia, rex] = [`Lucia ${tag}`, `Rex ${tag}`];
  await page.goto(people);

  for (const [name, role] of [[lucia, "Child"], [rex, "Pet"]]) {
    await page.getByRole("button", { name: "Add member" }).click();
    await modal(page).getByLabel("Name").fill(name);
    await modal(page).getByLabel("Role").selectOption(role);
    await expect(modal(page).getByLabel("Manager")).toHaveCount(0);
    await modal(page).locator("button[type=submit]").click();
    await expect(card(page, name)).toBeVisible();
  }

  await expect(card(page, lucia).getByRole("button", { name: "Grant access" })).toBeVisible();
  await expect(card(page, rex).getByRole("button", { name: "Grant access" })).toHaveCount(0);
});

test("the directory shows managers first and then the others by name", async ({ page }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  for (const [name, role, manager] of [["Rex", "Pet", false], ["Diego", "Child", false], ["Marta", "Adult", false], ["Bruno", "Adult", false], ["Zoe", "Adult", true]] as const)
    await person(home, `${name} ${tag}`, role, manager);
  await page.goto(people);

  await expect(card(page, tag)).toHaveCount(5);
  const names = await card(page, tag).getByText(new RegExp(`${tag}$`)).allTextContents();
  expect(names.map((name) => name.split(" ")[0])).toEqual(["Zoe", "Bruno", "Marta", "Diego", "Rex"]);
});

test("a manager changes the details of a person", async ({ page }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  await person(home, `Diego ${tag}`, "Child");
  await page.goto(people);

  await card(page, `Diego ${tag}`).getByRole("button", { name: /details$/ }).click();
  await panel(page, `Diego ${tag}`).getByRole("button", { name: "Edit profile" }).click();
  await modal(page).locator("#ep-name").fill(`James ${tag}`);
  await modal(page).locator("#ep-role").selectOption("Adult");
  await modal(page).locator("#ep-phone").fill("600 000 003");
  await modal(page).locator("button[type=submit]").click();

  await expect(modal(page)).toHaveCount(0);
  await expect(card(page, `James ${tag}`)).toContainText("Adult");
  await panel(page, `James ${tag}`).getByRole("button", { name: "Contacts" }).click();
  await expect(panel(page, `James ${tag}`).getByText("600 000 003")).toBeVisible();
});

test("a person who is not a manager changes their own details and nothing else", async ({ page, browser }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  const child = await person(home, `Lucas ${tag}`, "Child");
  const other = `Marta ${tag}`;
  await person(home, other);
  const context = await browser.newContext({ baseURL: test.info().project.use.baseURL });
  const own = await context.newPage();
  await signInAs(own, home, child);
  await own.goto(people);

  await expect(card(own, other)).toBeVisible();
  await expect(own.getByRole("button", { name: "Add member" })).toHaveCount(0);
  await expect(own.getByRole("button", { name: /Grant access|Disable access/ })).toHaveCount(0);
  await card(own, other).getByRole("button", { name: /details$/ }).click();
  await expect(panel(own, other).getByText("Adult")).toHaveCount(2);
  await expect(panel(own, other).getByRole("button", { name: "Edit profile" })).toHaveCount(0);
  await panel(own, other).getByRole("button", { name: "Close", exact: true }).click();

  await own.goto("/account");
  await own.getByRole("button", { name: "Edit profile" }).click();
  await expect(modal(own).locator("#ep-role")).toBeDisabled();
  await modal(own).locator("#ep-name").fill(`Luke ${tag}`);
  await modal(own).locator("#ep-birth").fill("2015-04-02");
  await modal(own).locator("#ep-preferred").fill(`Lu ${tag}`);
  await modal(own).locator("button[type=submit]").click();
  await expect(modal(own)).toHaveCount(0);
  await page.goto(people);
  await expect(card(page, `Lu ${tag}`)).toContainText("Child");

  await own.goto("/family-settings?tab=household");
  await expect(own.getByLabel("Household name")).toBeDisabled();
  await context.close();
});

test("the name and the first day of the week that a manager sets are for everyone", async ({ page, browser }) => {
  const home = await openHousehold(page);
  const before = await home.send<Record<string, string | null>>("GET", "/api/families/mine");
  const tag = randomUUID().slice(0, 8);
  const marta = await person(home, `Marta ${tag}`);
  const context = await browser.newContext({ baseURL: test.info().project.use.baseURL });
  const other = await context.newPage();
  await signInAs(other, home, marta);

  try {
    await page.goto("/family-settings?tab=household");
    await page.locator("#household-name").fill(`Casa ${tag}`);
    await page.locator("#first-day").selectOption("sunday");
    await page.getByRole("button", { name: "Save settings" }).click();
    await expect(page.getByText("Settings saved.")).toBeVisible();

    await other.goto("/meal-planning");
    await expect(other).toHaveTitle(`Casa ${tag}`);
    await other.goto("/agenda?mode=week&date=2030-01-09");
    await expect(other.locator(".wg-day-header").first()).toContainText(/Sun/i);
  } finally {
    await home.send("PUT", `/api/families/${home.familyId}/settings`, { name: before.name, primaryLanguageCode: before.primaryLanguageCode,
      firstDayOfWeek: before.firstDayOfWeek ?? "monday", dateFormatPreference: before.dateFormatPreference });
    await context.close();
  }
});

test("the icon that a manager picks is shown to everyone, until the initials come back", async ({ page, browser }) => {
  const home = await openHousehold(page);
  const marta = await person(home, `Marta ${randomUUID().slice(0, 8)}`);
  const context = await browser.newContext({ baseURL: test.info().project.use.baseURL });
  const other = await context.newPage();
  await signInAs(other, home, marta);
  const tabIcon = (on: Page) => on.locator('link[rel="icon"]');
  await page.goto("/family-settings?tab=household");
  await expect(page.locator(".family-mark-initials").first()).toBeVisible();

  await page.getByLabel("Family icon").setInputFiles({ name: "icon.png", mimeType: "image/png",
    buffer: Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGPwMOj5DwADzAIE00AHpgAAAABJRU5ErkJggg==", "base64") });
  await page.getByRole("button", { name: "Save settings" }).click();
  await expect(page.getByText("Settings saved.")).toBeVisible();
  await expect(page.locator("img.family-mark").first()).toBeVisible();
  const icon = (await page.locator("img.family-mark").first().getAttribute("src"))!;

  await other.goto("/family-settings?tab=household");
  await expect(other.locator("img.family-mark").first()).toHaveAttribute("src", icon);
  await expect(tabIcon(other)).toHaveAttribute("href", icon);
  await expect(other.getByLabel("Family icon")).toHaveCount(0);

  await page.getByRole("button", { name: "Use initials" }).click();
  await page.getByRole("button", { name: "Save settings" }).click();
  await expect(page.locator("img.family-mark")).toHaveCount(0);
  await other.reload();
  await expect(other.locator(".family-mark-initials").first()).toBeVisible();
  await expect(tabIcon(other)).not.toHaveAttribute("href", icon);
  await context.close();
});
