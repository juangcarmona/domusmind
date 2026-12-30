import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, type HouseholdSession } from "./household-session.fixture";

// What a person sees of the Agenda in each scope and mode, on a desktop and on a phone. Plans are in calendar.e2e.ts.
const PHONE = { width: 390, height: 844 };
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
// Each test has a week of its own, so that the entries of the others do not appear in it.
let week = Math.floor(Math.random() * 2000) * 10;
const ownDay = () => new Date(Date.UTC(2030, 0, 2 + 7 * week++)).toISOString().slice(0, 10);

const addPerson = async (home: HouseholdSession, name: string) => (await home.send<{ memberId: string }>(
  "POST", `/api/families/${home.familyId}/members`, { name, role: "Adult" })).memberId;
const plan = (home: HouseholdSession, title: string, date: string, details: object = {}) => home.send(
  "POST", "/api/events", { familyId: home.familyId, title, date, ...details });
const task = (home: HouseholdSession, title: string, dueDate: string) => home.send(
  "POST", "/api/tasks", { familyId: home.familyId, title, dueDate });
const listItem = async (home: HouseholdSession, name: string, dueDate: string, important = false) => {
  const { listId } = await home.send<{ listId: string }>("POST", "/api/shared-lists", { familyId: home.familyId, name: unique("Shopping") });
  const { itemId } = await home.send<{ itemId: string }>("POST", `/api/shared-lists/${listId}/items`, { name });
  await home.send("PATCH", `/api/shared-lists/${listId}/items/${itemId}/temporal`, { dueDate });
  if (important) await home.send("PATCH", `/api/shared-lists/${listId}/items/${itemId}/importance`, { importance: true });
};
const cell = (page: Page, name: string) => page.locator(".tp-cell").filter({ has: page.getByRole("button", { name, exact: true }) });
const entries = (page: Page) => page.locator(".wg-item-title");

test("the board shows two entries of each person and opens the rest in place, one person at a time", async ({ page }) => {
  const home = await openHousehold(page);
  const [day, marta, luis] = [ownDay(), unique("Marta"), unique("Luis")];
  const people = { [marta]: await addPerson(home, marta), [luis]: await addPerson(home, luis) };
  for (const name of [marta, luis])
    for (const hour of ["09", "11", "13", "15", "17"]) await plan(home, `${name} at ${hour}`, day, { time: `${hour}:00`, participantMemberIds: [people[name]] });
  const milk = unique("Milk");
  await listItem(home, milk, day);
  await page.goto(`/agenda?date=${day}`);

  await expect(cell(page, marta).locator(".wg-item-title")).toHaveText([`${marta} at 09`, `${marta} at 11`]);
  await cell(page, marta).getByText("+3").click();
  await expect(cell(page, marta).locator(".wg-item-title")).toHaveCount(5);
  await cell(page, luis).getByText("+3").click();

  await expect(cell(page, luis).locator(".wg-item-title")).toHaveCount(5);
  await expect(cell(page, marta).locator(".wg-item-title")).toHaveCount(2);
  await expect(page.locator(".tp-cell--household").getByText(milk)).toBeVisible();
  await expect(page.locator(".tp-member-grid").getByText(milk)).toHaveCount(0);
  const top = async (selector: string) => (await page.locator(selector).boundingBox())!.y;
  expect(await top(".tp-cell--household"), "what concerns everyone comes first").toBeLessThan(await top(".tp-member-grid"));
});

test("each kind of entry is told apart, and what needs attention comes first in the day and in the week", async ({ page }) => {
  const home = await openHousehold(page);
  const day = ownDay();
  const [important, bread, dentist, iron, trip] = ["Pay trip", "Bread", "Dentist", "Iron", "School trip"].map(unique);
  await listItem(home, bread, day);
  await listItem(home, important, day, true);
  await plan(home, trip, day);
  await plan(home, dentist, day, { time: "09:00" });
  await task(home, iron, day);
  const order = [iron, important, dentist, trip, bread];

  await page.goto(`/agenda?date=${day}`);
  const household = page.locator(".tp-cell--household");
  await expect(household.locator(".wg-item-title")).toHaveText(order);
  const glyphs = await household.locator(".wg-item-glyph").allTextContents();
  expect(new Set(glyphs.map((glyph) => glyph.trim())).size, "a Plan with and without a time share their mark").toBe(4);
  await expect(household.locator(".wg-item").filter({ hasText: bread }).locator(".wg-item-readonly-cue")).toHaveText("List");

  await page.goto(`/agenda?date=${day}&mode=week`);
  await expect(page.locator(".wg-row--shared .wg-item-title")).toHaveText(order);
});

test("the day of a person is a timeline, with what has no time above it", async ({ page }) => {
  const home = await openHousehold(page);
  const day = ownDay();
  const marta = await addPerson(home, unique("Marta"));
  const [dentist, trip] = [unique("Dentist"), unique("School trip")];
  await plan(home, dentist, day, { time: "09:00", endDate: day, endTime: "10:00", participantMemberIds: [marta] });
  await plan(home, trip, day, { participantMemberIds: [marta] });
  await page.goto(`/agenda/members/${marta}?date=${day}`);

  await expect(page.locator(".mday-section--untimed").getByText(trip)).toBeVisible();
  await expect(page.locator(".mday-section--untimed").getByText(dentist)).toHaveCount(0);
  const top = async (text: string) => (await page.locator(".hour-timeline").getByText(text, { exact: true }).boundingBox())!.y;
  const block = (await page.locator(".hour-timeline").getByRole("button").filter({ hasText: dentist }).boundingBox())!;
  const hour = await top("10:00") - await top("09:00");
  expect(Math.abs(block.height - hour)).toBeLessThan(4);
  await expect(page.locator(".hour-timeline").getByText("06:00", { exact: true })).toBeAttached();
  await expect(page.locator(".hour-timeline").getByText("23:00", { exact: true })).toBeAttached();
});

test("a new entry starts with the person, the day and the time where it was asked for", async ({ page }) => {
  const home = await openHousehold(page);
  const [day, name] = [ownDay(), unique("Marta")];
  const marta = await addPerson(home, name);
  await plan(home, unique("Dentist"), day, { time: "09:00", endDate: day, endTime: "10:00", participantMemberIds: [marta] });
  await page.goto(`/agenda/members/${marta}?date=${day}`);

  await page.locator(".hour-timeline").getByRole("button", { name: "15:00" }).click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();

  await expect(page.locator("#plan-form-start-date")).toHaveValue(day);
  await expect(page.locator("#plan-form-start-time")).toHaveValue("15:00");
  await expect(page.locator("label").filter({ hasText: name }).getByRole("checkbox")).toBeChecked();
  await page.locator("#plan-form-start-time").fill("16:00");
  await expect(page.locator("#plan-form-start-time")).toHaveValue("16:00");

  await page.goto(`/agenda?date=${day}`);
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
  await expect(page.locator("#plan-form-start-date")).toHaveValue(day);
  await expect(page.locator("#plan-form-scope")).toHaveValue("Household");
  await expect(page).toHaveURL(/\/agenda\?/);
});

test("a day of the week starts something new for that person or for the household", async ({ page }) => {
  const home = await openHousehold(page);
  const [day, name, title] = [ownDay(), unique("Marta"), unique("Swimming")];
  await addPerson(home, name);
  const label = new Date(`${day}T00:00:00`).toLocaleDateString("en", { weekday: "long", month: "long", day: "numeric" });
  await page.goto(`/agenda?date=${day}&mode=week`);

  await page.getByRole("button", { name: `Add for ${name}, ${label}` }).click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
  await expect(page.locator("#plan-form-start-date")).toHaveValue(day);
  await expect(page.locator("label").filter({ hasText: name }).getByRole("checkbox")).toBeChecked();
  await page.locator("#plan-form-title").fill(title);
  await page.getByRole("button", { name: "Schedule", exact: true }).click();

  await expect(page.locator(".wg-row").filter({ hasText: name }).getByText(title)).toBeVisible();
  await page.getByRole("button", { name: `Add for Household, ${label}` }).click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
  await expect(page.locator("#plan-form-scope")).toHaveValue("Household");
});

test("an entry opens beside the Agenda on a desktop and over it on a phone", async ({ page }) => {
  const home = await openHousehold(page);
  const [day, title] = [ownDay(), unique("Dentist")];
  await plan(home, title, day, { time: "09:00" });
  await page.goto(`/agenda?date=${day}`);
  const url = page.url();

  await entries(page).filter({ hasText: title }).click();
  const [panel, board] = [page.locator(".inspector-panel"), page.locator(".today-board")];
  await expect(panel.locator("#plan-form-title")).toHaveValue(title);
  await expect(board).toBeVisible();
  expect((await panel.boundingBox())!.x).toBeGreaterThanOrEqual((await board.boundingBox())!.x + (await board.boundingBox())!.width - 1);
  await panel.getByRole("button", { name: /close/i }).click();
  await expect(panel).toHaveCount(0);
  expect(page.url()).toBe(url);

  await page.setViewportSize(PHONE);
  await page.reload();
  await entries(page).filter({ hasText: title }).click();
  await expect(page.locator(".bottom-sheet").locator("#plan-form-title")).toHaveValue(title);
  expect(page.url()).toBe(url);
});

test("the month puts each day under its day of the week and counts its entries, in both scopes", async ({ page }) => {
  const home = await openHousehold(page);
  const marta = await addPerson(home, unique("Marta"));
  const year = 2100 + Math.floor(Math.random() * 700);
  const date = new Date(Date.UTC(year, 0, 31));
  const label = date.toLocaleDateString("en-US", { weekday: "long", month: "long", day: "numeric", year: "numeric", timeZone: "UTC" });
  await plan(home, unique("Dinner"), `${year}-01-31`, { time: "21:00" });
  await plan(home, unique("Dentist"), `${year}-01-31`, { time: "09:00" });

  for (const scope of ["/agenda", `/agenda/members/${marta}`]) {
    await page.goto(`${scope}?date=${year}-01-30&mode=month`);
    const last = page.getByRole("button", { name: label });
    const weekday = page.locator(".coord-month-weekday").nth((date.getUTCDay() + 6) % 7);
    await expect(weekday).toHaveText(new RegExp(label.slice(0, 3), "i"));
    const [day, header] = [(await last.boundingBox())!, (await weekday.boundingBox())!];
    expect(Math.abs(day.x + day.width / 2 - header.x - header.width / 2)).toBeLessThan(3);
    await expect(last).toContainText(scope === "/agenda" ? "2" : "+1");
    await last.click();
    await expect(page.locator(".agenda-selected-date")).toHaveText(label);
    await expect(entries(page)).toHaveCount(2);
    await expect(page.getByRole("tab", { name: "Month", exact: true })).toHaveAttribute("aria-selected", "true");

    await page.getByRole("button", { name: "Next month" }).first().click();
    await expect(page.locator(".agenda-date-text")).toHaveText(`February ${year}`);
    await page.getByRole("button", { name: "Next month" }).first().click();
    await expect(page.locator(".agenda-date-text")).toHaveText(`March ${year}`);
  }
});

test("on a phone a person changes scope, mode and day and creates a Plan without scrolling sideways", async ({ browser }) => {
  const context = await browser.newContext({ viewport: PHONE, hasTouch: true, isMobile: true });
  const page = await context.newPage();
  try {
    const home = await openHousehold(page);
    const day = ownDay();
    await page.goto(`/agenda?date=${day}`);
    const fits = async () => expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
    await expect(page.locator(".agenda-scope-row")).toBeInViewport();
    await expect(page.locator(".agenda-view-tabs")).toBeInViewport();
    for (const scope of ["household", "person"]) {
      if (scope === "person") await page.locator(".agenda-scope-pill").nth(1).click();
      for (const mode of ["Day", "Week", "Month"]) {
        await page.getByRole("tab", { name: mode, exact: true }).click();
        await expect(page.getByRole("tab", { name: mode, exact: true })).toHaveAttribute("aria-selected", "true");
        await fits();
      }
    }

    await page.goto(`/agenda?date=${day}&mode=week`);
    const other = page.locator(".pmws-strip button").nth(new Date(`${day}T00:00:00`).getDay() === 1 ? 1 : 0);
    await other.click();
    await expect(page.locator(".pmws-selected-date")).toContainText((await other.locator(".pmws-day-num").textContent())!);

    await page.goto(`/agenda?date=${day}`);
    await expect(page.locator(".today-board")).toBeVisible();
    const shown = await page.locator(".agenda-date-text").textContent();
    const swipe = (from: number, to: number) => page.locator(".agenda-canvas").evaluate((canvas, [x1, x2]) => {
      const touch = (x: number) => new Touch({ identifier: 1, target: canvas, clientX: x, clientY: 400 });
      canvas.dispatchEvent(new TouchEvent("touchstart", { bubbles: true, touches: [touch(x1)], changedTouches: [touch(x1)] }));
      canvas.dispatchEvent(new TouchEvent("touchend", { bubbles: true, touches: [], changedTouches: [touch(x2)] }));
    }, [from, to]);
    await swipe(300, 100);
    await expect(page.locator(".agenda-date-text")).not.toHaveText(shown!);
    await swipe(100, 300);
    await expect(page.locator(".agenda-date-text")).toHaveText(shown!);

    const title = unique("Swimming");
    await page.locator(".agenda-fab").click();
    await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
    await page.locator("#plan-form-title").fill(title);
    await page.getByRole("button", { name: "Schedule", exact: true }).click();
    await expect(entries(page).filter({ hasText: title })).toBeVisible();
    expect(home.familyId).toBeTruthy();
  } finally {
    await context.close();
  }
});
