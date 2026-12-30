import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold } from "./household-session.fixture";

// The shell that every surface shares, and Settings. Each surface has its own file.
const PHONE = { width: 390, height: 844 };
const SURFACES = [["Agenda", /\/agenda/], ["Lists", /\/lists/], ["Meals", /\/meal-planning/], ["Areas", /\/areas/], ["Chats", /\/chats/], ["Homes", /\/homes/], ["Inventory", /\/assets/]] as const;
const rail = (page: Page) => page.getByRole("complementary", { name: "Primary navigation" });
const current = (page: Page) => page.locator("nav [aria-current=page]").filter({ visible: true });

test("a person moves between the surfaces inside the same shell, which marks where they are", async ({ page }) => {
  const home = await openHousehold(page);
  await page.goto("/");
  await expect(page).toHaveURL(/\/agenda/);
  const frame = await rail(page).boundingBox();

  for (const [name, address] of SURFACES) {
    await rail(page).getByRole("link", { name, exact: true }).click();
    await expect(page).toHaveURL(address);
    await expect(current(page)).toHaveText(name);
    expect(await rail(page).boundingBox()).toEqual(frame);
    await expect(page.locator("main.app-main")).not.toBeEmpty();
  }

  await page.goto(`/agenda/members/${home.memberId}`);
  await expect(current(page)).toHaveText("Agenda");
});

test("on a phone the navigation opens over the surface and leaves it the whole screen", async ({ page }) => {
  await page.setViewportSize(PHONE);
  await openHousehold(page);
  await page.goto("/agenda");
  await expect(rail(page)).toBeHidden();
  expect((await page.locator("main.app-main").boundingBox())!.width).toBe(PHONE.width);

  for (const [name, address] of SURFACES) {
    await page.getByRole("button", { name: "Open navigation" }).click();
    const drawer = page.getByRole("navigation", { name: "Mobile navigation" });
    await drawer.getByRole("link", { name, exact: true }).click();
    await expect(page).toHaveURL(address);
    await expect(drawer).toHaveCount(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth), `${name} fits`).toBeLessThanOrEqual(0);
  }
});

test("a person adds things and reads them without leaving where they are", async ({ page }) => {
  const home = await openHousehold(page);
  const [area, plan, item] = ["Garden", "Buy plants", "Soil"].map((name) => `${name} ${randomUUID().slice(0, 8)}`);
  await home.send("POST", "/api/responsibility-domains", { familyId: home.familyId, name: area, color: "#2F855A" });
  const { listId } = await home.send<{ listId: string }>("POST", "/api/shared-lists", { familyId: home.familyId, name: `Garden ${randomUUID().slice(0, 8)}` });

  await page.goto("/areas");
  await page.getByText(area).first().click();
  await page.locator(".inspector-panel").getByRole("button", { name: "+ Plan" }).click();
  await page.locator("#plan-form-title").fill(plan);
  await page.locator("#plan-form-start-date").fill("2030-03-12");
  await page.getByRole("button", { name: "Schedule", exact: true }).click();
  await expect(page.locator("#plan-form-title")).toHaveCount(0);
  await expect(page).toHaveURL(/\/areas/);

  await page.goto(`/lists/${listId}`);
  const add = page.locator(".lists-quick-add input[type=text]").filter({ visible: true }).first();
  await add.fill(item);
  await add.press("Enter");
  await expect(page.locator(".li-row").filter({ hasText: item })).toBeVisible();
  await expect(page).toHaveURL(new RegExp(`/lists/${listId}`));
});

test("Settings opens on the profile of the person, with their calendars, and repeats no other surface", async ({ page }) => {
  const home = await openHousehold(page);
  const me = (await home.send<{ memberId: string; name: string }[]>("GET", `/api/families/${home.familyId}/members`)).find((person) => person.memberId === home.memberId)!;
  await page.goto("/agenda");
  await page.getByRole("button", { name: "Open account menu" }).click();
  await page.getByRole("menuitem", { name: "Settings" }).click();

  await expect(page.getByRole("tab", { name: "My profile" })).toHaveAttribute("aria-selected", "true");
  const panel = page.getByRole("tabpanel");
  await expect(panel).toContainText(me.name);
  await expect(panel.getByRole("button", { name: "Connect Outlook" })).toBeInViewport();
  await expect(panel.getByRole("heading", { name: "Account" })).toBeVisible();
  await expect(rail(page)).toBeVisible();
  await expect(page.getByRole("tab")).toHaveText(["My profile", "Household", "People", "Home connections", "Agent operations", "Telegram", "About"]);
  await page.getByRole("tab", { name: "Household" }).click();
  await expect(page).toHaveURL(/tab=household/);
  await expect(panel.getByLabel("Household name")).toBeVisible();
});
