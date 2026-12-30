import { randomInt, randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, type HouseholdSession } from "./household-session.fixture";

// What a person sees of Meals and Recipes. Each test checks one or more Structured Behaviours of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/MealPlanning/Behaviours.
// Midnight here is still yesterday in UTC, which is how a week once moved by six or eight days.
test.use({ timezoneId: "Europe/Madrid" });

const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const iso = (date: Date) => date.toISOString().slice(0, 10);
const addDays = (day: string, days: number) => iso(new Date(Date.parse(day) + days * 86_400_000));
/** A Monday of its own for each test, far from the other journeys. */
const week = () => addDays("2030-01-07", 7 * 3 * randomInt(20_000));

const cell = (page: Page, text: string) => page.locator(".mp-slot-cell").filter({ hasText: text });
const slot = (page: Page, day: number, meal: string) =>
  page.locator(".mp-week-grid-day-col").nth(day).locator(".mp-slot-cell").filter({ hasText: meal });
const inspector = (page: Page) => page.locator(".mp-slot-inspector").filter({ visible: true });
const save = (page: Page) => inspector(page).getByRole("button", { name: "Save", exact: true });
const library = (page: Page) => page.locator(".rl-recipe-row");
const detail = (page: Page) => page.locator(".rl-detail-pane").filter({ visible: true });

async function recipe(home: HouseholdSession, name: string, more: object = {}) {
  const recipeId = randomUUID();
  await home.send("POST", "/api/recipes", { recipeId, familyId: home.familyId, name, ...more });
  return recipeId;
}
async function plan(home: HouseholdSession, weekStart: string) {
  const mealPlanId = randomUUID();
  await home.send("POST", "/api/meal-plans", { mealPlanId, familyId: home.familyId, weekStart });
  return mealPlanId;
}
const assign = (home: HouseholdSession, planId: string, day: string, meal: string, content: object) =>
  home.send("PUT", `/api/meal-plans/${planId}/slots/${day}/${meal}`, content);

test("a person starts a week, moves between weeks and comes back to this one", async ({ page }) => {
  await openHousehold(page);
  const start = week();
  await page.goto(`/meal-planning/${start}`);

  await page.getByRole("button", { name: "Copy from previous week" }).click();
  await expect(page.getByText("No meal plan found for the previous week.")).toBeVisible();
  await page.getByRole("button", { name: "Start from scratch" }).click();
  await expect(page.locator(".mp-slot-cell")).toHaveCount(35);
  await expect(page.locator(".mp-slot-cell--empty")).toHaveCount(35);
  await expect(page.locator(".mp-plan-status")).toHaveText("Draft");
  await expect(page.locator(".mp-week-grid-day-label-full")).toHaveText(
    ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]);
  await expect(page.locator(".mp-week-grid-day-col").first().locator(".mp-slot-cell-type")).toHaveText(
    ["Breakfast", "Mid-morning", "Lunch", "Afternoon", "Dinner"]);

  await page.getByRole("button", { name: "Next week" }).click();
  await expect(page).toHaveURL(`/meal-planning/${addDays(start, 7)}`);
  await page.getByRole("button", { name: "Previous week", exact: true }).click();
  await page.getByRole("button", { name: "Previous week", exact: true }).click();
  await expect(page).toHaveURL(`/meal-planning/${addDays(start, -7)}`);
  await page.getByRole("button", { name: "This week" }).click();
  await expect(page).toHaveURL("/meal-planning");
  await expect(page.getByRole("button", { name: "This week" })).toHaveCount(0);
});

test("Meals opens on this week with today marked, and offers to start the next one", async ({ page }) => {
  const home = await openHousehold(page);
  const today = new Date().toLocaleDateString("sv-SE", { timeZone: "Europe/Madrid" });
  const weekday = (new Date(today).getUTCDay() + 6) % 7;
  await plan(home, addDays(today, -weekday));

  await page.goto("/meal-planning");

  await expect(page.locator(".mp-week-grid-day-header[aria-current=date]")).toHaveCount(1);
  await expect(page.locator(".mp-week-grid-day-header").nth(weekday)).toHaveAttribute("aria-current", "date");
  await expect(page.locator(".mp-slot-cell")).toHaveCount(35);
  await page.getByRole("button", { name: "Next week" }).click();
  await expect(page.getByRole("button", { name: "Start from scratch" })).toBeVisible();
  await expect(page.locator(".mp-slot-cell")).toHaveCount(0);
});

test("a person plans a meal with a recipe that suits it, reads its details, and clears it", async ({ page }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  const [stew, fruit] = [`Stew ${tag}`, `Fruit salad ${tag}`];
  await recipe(home, stew, { allowedMealTypes: ["Dinner"], servings: 4, prepTimeMinutes: 15, cookTimeMinutes: 30 });
  await recipe(home, fruit);
  const start = week();
  await plan(home, start);
  await page.goto(`/meal-planning/${start}`);

  await slot(page, 1, "Breakfast").click();
  await inspector(page).getByRole("button", { name: "Recipe", exact: true }).click();
  await expect(save(page)).toBeDisabled();
  await inspector(page).getByPlaceholder("Search recipes…").fill(tag);
  await expect(page.locator(".mp-recipe-picker-item-name")).toHaveText([fruit]);

  await slot(page, 1, "Dinner").click();
  await inspector(page).getByRole("button", { name: "Recipe", exact: true }).click();
  await inspector(page).getByPlaceholder("Search recipes…").fill(tag);
  await expect(page.locator(".mp-recipe-picker-item-name")).toHaveText([fruit, stew]);
  await inspector(page).getByRole("button", { name: stew }).click();
  await save(page).click();
  await expect(slot(page, 1, "Dinner")).toContainText(stew);
  await expect(slot(page, 1, "Dinner")).toContainText("4 servings · 45 min");

  await inspector(page).getByRole("button", { name: "Unplanned" }).click();
  await save(page).click();
  await expect(cell(page, stew)).toHaveCount(0);
  await expect(page.locator(".mp-slot-cell")).toHaveCount(35);
});

test("a person copies a meal from the previous day and clears it from its detail", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  await assign(home, await plan(home, start), "Monday", "Lunch", { mealSourceType: "FreeText", freeText: "Rice", notes: "For five", isLocked: true });
  await page.goto(`/meal-planning/${start}`);
  const copy = inspector(page).getByRole("button", { name: "Copy from the previous day" });

  await slot(page, 0, "Lunch").click();
  await expect(copy).toHaveCount(0);
  await slot(page, 1, "Lunch").click();
  await copy.click();
  await expect(slot(page, 1, "Lunch")).toContainText("Rice");
  await expect(inspector(page).getByLabel("Meal label")).toHaveValue("Rice");
  await expect(inspector(page).getByLabel("Notes")).toHaveValue("For five");
  await expect(inspector(page).getByRole("checkbox", { name: "Locked" })).not.toBeChecked();
  await expect(inspector(page).getByRole("checkbox", { name: "Optional" })).not.toBeChecked();

  await inspector(page).getByRole("button", { name: "Clear slot" }).click();
  await expect(slot(page, 1, "Lunch")).not.toContainText("Rice");
  await expect(slot(page, 0, "Lunch")).toContainText("Rice");
});

test("a week that somebody else has just planned is shown with a notice", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  await page.goto(`/meal-planning/${start}`);
  await expect(page.getByRole("button", { name: "Copy from previous week" })).toBeEnabled();
  await assign(home, await plan(home, start), "Monday", "Dinner", { mealSourceType: "FreeText", freeText: "Tacos" });

  await page.getByRole("button", { name: "Copy from previous week" }).click();

  await expect(page.getByText("This week already has a meal plan.")).toBeVisible();
  await expect(slot(page, 0, "Dinner")).toContainText("Tacos");
});

test("a locked meal changes only after a person unlocks it", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  await assign(home, await plan(home, start), "Monday", "Breakfast", { mealSourceType: "FreeText", freeText: "Porridge" });
  await page.goto(`/meal-planning/${start}`);

  await slot(page, 0, "Breakfast").click();
  await inspector(page).getByRole("checkbox", { name: "Locked" }).check();
  await save(page).click();
  await expect(slot(page, 0, "Breakfast").getByLabel("Locked")).toBeVisible();
  await expect(inspector(page).getByLabel("Meal label")).toBeDisabled();

  await inspector(page).getByRole("checkbox", { name: "Locked" }).uncheck();
  await inspector(page).getByLabel("Meal label").fill("Toast");
  await save(page).click();
  await expect(slot(page, 0, "Breakfast")).toContainText("Toast");
  await expect(slot(page, 0, "Breakfast").getByLabel("Locked")).toHaveCount(0);
});

test("a person activates the plan and finishes the week, which stays as history", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  await assign(home, await plan(home, start), "Friday", "Dinner", { mealSourceType: "FreeText", freeText: "Pizza" });
  await page.goto(`/meal-planning/${start}`);

  await expect(page.getByRole("button", { name: "Finish week" })).toHaveCount(0);
  await page.getByRole("button", { name: "Activate plan" }).click();
  await expect(page.locator(".mp-plan-status")).toHaveText("Active");
  await page.getByRole("button", { name: "Finish week" }).click();
  await page.locator(".modal").getByRole("button", { name: "Cancel" }).click();
  await expect(page.locator(".mp-plan-status")).toHaveText("Active");
  await page.getByRole("button", { name: "Finish week" }).click();
  await page.locator(".modal").getByRole("button", { name: "Finish week" }).click();
  await expect(page.locator(".mp-plan-status")).toHaveText("Completed");
  await page.reload();

  await expect(page.getByText("This week is finished and does not change.")).toBeVisible();
  for (const name of ["Activate plan", "Finish week", "Shopping list"])
    await expect(page.locator(".mp-plan-actions").getByRole("button", { name })).toHaveCount(0);
  await slot(page, 4, "Dinner").click();
  await expect(inspector(page).getByLabel("Meal label")).toHaveValue("Pizza");
  await expect(inspector(page).getByLabel("Meal label")).toBeDisabled();
  await expect(inspector(page).getByRole("checkbox")).toHaveCount(0);
});

test("a person copies last week and gets a new shopping list for the copy", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  const [soup, lentils] = [unique("Soup"), unique("Lentils")];
  const recipeId = await recipe(home, soup, { ingredients: [{ name: lentils, quantity: 300, unit: "g" }] });
  const source = await plan(home, start);
  await assign(home, source, "Tuesday", "Lunch", { mealSourceType: "Recipe", recipeId });
  await home.send("POST", `/api/meal-plans/${source}/shopping-list`, { familyId: home.familyId });
  await page.goto(`/meal-planning/${addDays(start, 7)}`);

  await page.getByRole("button", { name: "Copy from previous week" }).click();
  await expect(slot(page, 1, "Lunch")).toContainText(soup);
  await expect(page.locator(".mp-plan-status")).toHaveText("Draft");
  await expect(page.getByRole("link", { name: "Open shopping list" })).toHaveCount(0);

  await page.getByRole("button", { name: "Shopping list" }).click();
  await expect(page).toHaveURL(/\/lists\//);
  await expect(page.getByText(lentils)).toBeVisible();
  await page.goto(`/meal-planning/${addDays(start, 7)}`);
  await expect(page.getByRole("link", { name: "Open shopping list" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Generate new shopping list" })).toBeEnabled();
});

test("the Agenda shows a planned meal apart from Plans and Tasks, and no empty one", async ({ page }) => {
  const home = await openHousehold(page);
  const start = week();
  const name = unique("Paella");
  const planId = await plan(home, start);
  await assign(home, planId, "Sunday", "Lunch", { mealSourceType: "Recipe", recipeId: await recipe(home, name) });

  await page.goto(`/agenda?mode=week&date=${addDays(start, 6)}`);

  const meal = page.locator(".wg-item--meal");
  await expect(meal).toHaveCount(1);
  await expect(meal).toContainText(`Lunch: ${name}`);
  await expect(meal.locator(".wg-item-readonly-cue")).toHaveText("Lunch");
});

test("a person creates, reads, edits and deletes a recipe in the library", async ({ page }) => {
  const home = await openHousehold(page);
  const tag = randomUUID().slice(0, 8);
  const [first, name, renamed] = [`Apple pie ${tag}`, `Bread ${tag}`, `Rye bread ${tag}`];
  await recipe(home, first);
  await page.goto("/recipes");
  const form = page.locator(".mp-modal");

  await page.getByRole("button", { name: "New recipe" }).click();
  await form.getByLabel("Name", { exact: true }).fill(first);
  await form.getByRole("button", { name: "Save" }).click();
  await expect(form.locator(".mp-form-error")).toContainText("already exists");
  await form.getByLabel("Name", { exact: true }).fill(name);
  await form.getByLabel("Cook time (min)").fill("40");
  await form.getByLabel("Servings").fill("6");
  await form.getByLabel("Tags (comma-separated)").fill("baking, slow");
  await form.getByRole("button", { name: "Mid-morning" }).click();
  await form.getByRole("button", { name: "Add ingredient" }).click();
  await form.getByLabel("Ingredient name").fill("Flour");
  await form.getByLabel("Quantity").fill("500");
  await form.getByLabel("Unit").fill("g");
  await form.getByRole("button", { name: "Save" }).click();

  await page.getByRole("searchbox").fill(tag);
  await expect(library(page).locator(".rl-recipe-row-name")).toHaveText([first, name]);
  await expect(library(page).nth(1).locator(".rl-recipe-row-meta-item")).toHaveText(
    ["40 min cooking", "6 servings", "2 tags", "1 ingredient"]);

  await library(page).filter({ hasText: name }).click();
  await expect(detail(page).locator(".rl-ingredient-row")).toHaveCount(1);
  await expect(detail(page).locator(".rl-ingredient-row")).toContainText("500 g");
  for (const text of [name, "40 min", "Mid-morning", "baking", "slow"]) await expect(detail(page)).toContainText(text);

  await detail(page).locator(".rl-detail-actions").getByRole("button", { name: "Edit" }).click();
  await form.getByLabel("Name", { exact: true }).fill(renamed);
  await form.getByLabel("Servings").fill("8");
  await form.getByRole("button", { name: "Save" }).click();
  await expect(detail(page).locator(".rl-detail-title")).toHaveText(renamed);
  await expect(library(page).filter({ hasText: renamed })).toContainText("8 servings");

  await detail(page).getByRole("button", { name: "Delete" }).click();
  await page.locator(".rl-delete-confirm").getByRole("button", { name: "Delete" }).click();
  await expect(library(page).locator(".rl-recipe-row-name")).toHaveText([first]);
});

test("a recipe of an Active plan is not deleted, and a deleted one leaves its meal without details", async ({ page }) => {
  const home = await openHousehold(page);
  const [used, old] = [unique("Curry"), unique("Goulash")];
  const start = week();
  const planId = await plan(home, start);
  await assign(home, planId, "Monday", "Dinner", { mealSourceType: "Recipe", recipeId: await recipe(home, used) });
  await home.send("POST", `/api/meal-plans/${planId}/activate`);
  const draft = await plan(home, addDays(start, 7));
  await assign(home, draft, "Monday", "Dinner", { mealSourceType: "Recipe", recipeId: await recipe(home, old) });
  await page.goto("/recipes");

  await library(page).filter({ hasText: used }).click();
  await detail(page).getByRole("button", { name: "Delete" }).click();
  await page.locator(".rl-delete-confirm").getByRole("button", { name: "Delete" }).click();
  await expect(page.getByText("This recipe is assigned to an active meal plan and cannot be deleted.")).toBeVisible();
  await page.locator(".rl-delete-confirm").getByRole("button", { name: "Cancel" }).click();
  await expect(library(page).filter({ hasText: used })).toBeVisible();

  await library(page).filter({ hasText: old }).click();
  await detail(page).getByRole("button", { name: "Delete" }).click();
  await page.locator(".rl-delete-confirm").getByRole("button", { name: "Delete" }).click();
  await expect(library(page).filter({ hasText: old })).toHaveCount(0);
  await page.goto(`/meal-planning/${addDays(start, 7)}`);
  await expect(slot(page, 0, "Dinner")).toContainText("Deleted recipe");
});

test("a person reads a recipe and starts a new one on a phone", async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 800 });
  const home = await openHousehold(page);
  const name = unique("Gazpacho");
  await recipe(home, name, { ingredients: [{ name: "Tomatoes", quantity: 1, unit: "kg" }] });
  await page.goto("/recipes");

  await library(page).filter({ hasText: name }).click();
  await expect(detail(page).locator(".rl-ingredient-row")).toContainText("Tomatoes");
  await page.reload();
  await page.getByRole("button", { name: "New recipe" }).click();
  await expect(page.locator(".mp-modal").getByLabel("Name", { exact: true })).toBeInViewport();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
});
