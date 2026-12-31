import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, signInAs, type HouseholdSession } from "./household-session.fixture";

// Setting the reminders of a Plan and the quiet hours. The rule for each time is checked through the API, in
// tests/backend/DomusMind.Api.Tests/Calendar/Behaviours/ReminderBehaviours.cs.
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const DAY = "2030-03-15"; // A Friday.
const remindersOf = async (home: HouseholdSession, title: string) => (await home.send<{
  events: { title: string; reminders: { minutesBefore: number; atItsOwnTime: boolean }[] }[] }>("GET", `/api/events?familyId=${home.familyId}`))
  .events.find((plan) => plan.title === title)?.reminders;
const group = (page: Page) => page.getByRole("group", { name: "Reminders" });
const item = (page: Page, name: string) => group(page).getByRole("listitem").filter({ hasText: name });
const quiet = (home: HouseholdSession, quietHoursStart: string, quietHoursEnd: string) => home.send<Record<string, unknown>>("GET", "/api/families/mine")
  .then((family) => home.send("PUT", `/api/families/${home.familyId}/settings`, { ...family, quietHoursStart, quietHoursEnd }));

test("a person adds reminders to a new Plan and sees when each one is sent", async ({ page }) => {
  const home = await openHousehold(page);
  await quiet(home, "22:00", "08:00");
  const title = unique("Train");
  await page.goto(`/agenda?date=${DAY}`);
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
  await page.locator("#plan-form-title").fill(title);
  await page.locator("#plan-form-start-time").fill("17:00");
  await page.locator("#plan-form-reminder").selectOption("120");
  await expect(item(page, "2 hours before")).toContainText(/sent on Friday, March 15.*03:00\sPM/);

  await page.locator("#plan-form-start-time").fill("07:30");
  await expect(item(page, "2 hours before")).toContainText(/quiet hours, on Friday, March 15.*05:30\sAM.*sent on Thursday, March 14.*09:55\sPM/);
  await page.locator("#plan-form-reminder").selectOption("60");
  await item(page, "1 hour before").getByLabel("Send it at 06:30 anyway").check();
  await expect(item(page, "1 hour before")).toContainText(/sent on Friday, March 15.*06:30\sAM/);
  await page.getByRole("button", { name: "Schedule", exact: true }).click();

  await expect(page.locator("#plan-form-title")).toHaveCount(0);
  expect(await remindersOf(home, title)).toEqual([{ minutesBefore: 60, atItsOwnTime: true }, { minutesBefore: 120, atItsOwnTime: false }]);
});

test("the reminders of a Plan are seen, changed and removed when it is opened", async ({ page }) => {
  const home = await openHousehold(page);
  await quiet(home, "22:00", "08:00");
  const title = unique("Trip");
  await home.send("POST", "/api/events", { familyId: home.familyId, title, date: "2030-03-16", time: "07:00",
    reminders: [{ minutesBefore: 60 }, { minutesBefore: 1440 }] });
  await page.goto("/agenda?date=2030-03-16");
  await page.getByText(title).first().click();

  await item(page, "1 hour before").getByRole("checkbox").check();
  await item(page, "1 day before").getByRole("button", { name: "Remove: 1 day before" }).click();
  await page.locator("#plan-form-reminder").selectOption("1440");
  await item(page, "1 day before").getByRole("button").click();
  await page.locator("#plan-form-reminder").selectOption("2880");
  await page.getByRole("button", { name: "Save", exact: true }).click();

  await expect.poll(() => remindersOf(home, title)).toEqual([{ minutesBefore: 60, atItsOwnTime: true }, { minutesBefore: 2880, atItsOwnTime: false }]);
});

test("a child is told that only an adult sends a reminder in quiet hours", async ({ page, browser }) => {
  const home = await openHousehold(page);
  await quiet(home, "22:00", "08:00");
  const { memberId } = await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, { name: unique("Vera"), role: "Child" });
  const context = await browser.newContext();
  try {
    const hers = await context.newPage();
    await signInAs(hers, home, memberId);
    await hers.goto(`/agenda?date=${DAY}`);
    await hers.getByRole("button", { name: "Add entry" }).first().click();
    await hers.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
    await hers.locator("#plan-form-start-time").fill("07:30");
    await hers.locator("#plan-form-reminder").selectOption("60");

    await expect(item(hers, "1 hour before")).toContainText("Only an adult can send it in quiet hours.");
    await expect(item(hers, "1 hour before").getByRole("checkbox")).toHaveCount(0);
  } finally {
    await context.close();
  }
});

test("a manager changes the quiet hours in Settings and the reminders follow them", async ({ page }) => {
  const home = await openHousehold(page);
  await quiet(home, "22:00", "08:00");
  try {
    await page.goto("/family-settings?tab=household");
    const hours = page.getByRole("group", { name: "Quiet hours" });
    await expect(hours.getByLabel("From")).toHaveValue("22:00");
    await expect(hours.getByLabel("To")).toHaveValue("08:00");
    await hours.getByLabel("From").fill("23:00");
    await hours.getByLabel("To").fill("07:00");
    await page.getByRole("button", { name: "Save settings" }).click();
    await expect(page.getByText("Settings saved")).toBeVisible();
    await page.reload();
    await expect(hours.getByLabel("From")).toHaveValue("23:00");

    await page.goto(`/agenda?date=${DAY}`);
    await page.getByRole("button", { name: "Add entry" }).first().click();
    await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
    await page.locator("#plan-form-start-time").fill("08:30");
    await page.locator("#plan-form-reminder").selectOption("60");
    await expect(item(page, "1 hour before")).toContainText(/It is sent on Friday, March 15.*07:30\sAM/);
  } finally {
    await quiet(home, "22:00", "08:00");
  }
});
