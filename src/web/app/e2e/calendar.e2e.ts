import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, signInAs, type HouseholdSession } from "./household-session.fixture";

// What a person sees of Plans, dated notes, private links and the Agenda. The rules and refusals are checked through the API,
// in tests/backend/DomusMind.Api.Tests/Calendar/Behaviours, and so is Outlook, which needs a simulated account.
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const day = (days = 0) => {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, "0"), String(date.getDate()).padStart(2, "0")].join("-");
};

interface Plan {
  title: string; date: string; time: string | null; endDate: string | null; endTime: string | null;
  status: string; description: string | null; participantMemberIds: string[];
}
const planOf = async (home: HouseholdSession, title: string) => (await home.send<{ events: Plan[] }>(
  "GET", `/api/events?familyId=${home.familyId}`)).events.find((plan) => plan.title === title);
const schedule = (home: HouseholdSession, title: string, details: object = {}) => home.send<{ calendarEventId: string }>(
  "POST", "/api/events", { familyId: home.familyId, title, date: day(), ...details });
const addPerson = async (home: HouseholdSession, name: string, role = "Adult") => (await home.send<{ memberId: string }>(
  "POST", `/api/families/${home.familyId}/members`, { name, role })).memberId;

const openDay = async (page: Page, date = day()) => {
  await page.goto(`/agenda?date=${date}`);
  await expect(page.getByRole("button", { name: "Add entry" }).first()).toBeVisible();
};
const newPlan = async (page: Page, title: string) => {
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Plan" }).click();
  await page.locator("#plan-form-title").fill(title);
};
const save = async (page: Page, name: "Schedule" | "Save") => {
  const saved = page.waitForResponse((response) => /\/api\/events(\/[^/]+\/reschedule)?$/.test(new URL(response.url()).pathname)
    && response.request().method() === "POST");
  await page.getByRole("button", { name, exact: true }).click();
  expect((await saved).ok()).toBe(true);
};
const tab = (page: Page, name: string) => page.getByRole("tab", { name, exact: true });

test("a person creates a Plan with only a title and a start", async ({ page }) => {
  const home = await openHousehold(page);
  const title = unique("Dentist");
  await openDay(page);
  await newPlan(page, title);
  await page.locator("#plan-form-start-time").fill("17:00");

  await save(page, "Schedule");

  await expect(page.getByText(title).first()).toBeVisible();
  expect(await planOf(home, title)).toMatchObject({ date: day(), time: "17:00", endDate: null, endTime: null, participantMemberIds: [] });
});

test("a person creates an all-day Plan for the people who take part", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Marta");
  const marta = await addPerson(home, name);
  const title = unique("School trip");
  await openDay(page);
  await newPlan(page, title);
  await page.locator("#plan-form-scope").selectOption("Members");
  await page.locator("label").filter({ hasText: name }).getByRole("checkbox").check();

  await save(page, "Schedule");

  await expect(page.getByText(title).first()).toBeVisible();
  expect(await planOf(home, title)).toMatchObject({ date: day(), time: null, participantMemberIds: [marta] });
});

test("moving a Plan from the Agenda keeps its description and its people", async ({ page }) => {
  const home = await openHousehold(page);
  const marta = await addPerson(home, unique("Marta"));
  const title = unique("Dentist");
  await schedule(home, title, { time: "17:00", endDate: day(), endTime: "18:00", description: "Bring the card", participantMemberIds: [marta] });
  await openDay(page);
  await page.getByText(title).first().click();
  await expect(page.locator("#plan-form-desc")).toHaveValue("Bring the card");

  await page.locator("#plan-form-start-time").fill("18:30");
  await page.locator("#plan-form-end-time").fill("19:30");
  await save(page, "Save");

  await expect(page.getByText("18:30").first()).toBeVisible();
  expect(await planOf(home, title)).toMatchObject({
    date: day(), time: "18:30", endTime: "19:30", description: "Bring the card", participantMemberIds: [marta] });
});

test("a cancelled Plan leaves the Agenda after a confirmation", async ({ page }) => {
  const home = await openHousehold(page);
  const title = unique("Swimming");
  await schedule(home, title, { time: "10:00" });
  await openDay(page);
  await page.getByText(title).first().click();

  page.once("dialog", (dialog) => void dialog.dismiss());
  await page.getByRole("button", { name: "Cancel event" }).click();
  expect(await planOf(home, title)).toMatchObject({ status: "Scheduled" });
  page.once("dialog", (dialog) => void dialog.accept());
  await page.getByRole("button", { name: "Cancel event" }).click();

  await expect(page.locator("#plan-form-title")).toHaveCount(0);
  await expect(page.getByText(title)).toHaveCount(0);
  expect(await planOf(home, title)).toMatchObject({ status: "Cancelled" });
});

test("a child plans for themselves and only reads the Plans that an adult made", async ({ page, browser }) => {
  const home = await openHousehold(page);
  const vera = await addPerson(home, unique("Vera"), "Child");
  const [dentist, football] = [unique("Dentist"), unique("Football")];
  await schedule(home, dentist, { time: "17:00", participantMemberIds: [vera] });
  const context = await browser.newContext();
  try {
    const hers = await context.newPage();
    await signInAs(hers, home, vera);
    await hers.goto(`/agenda/members/${vera}?date=${day()}`);
    await hers.getByText(dentist).first().click();
    await expect(hers.getByText("Only an adult can change this Plan.")).toBeVisible();
    await expect(hers.locator("#plan-form-title")).toBeDisabled();
    await expect(hers.getByRole("button", { name: "Cancel event" })).toHaveCount(0);
    await expect(hers.getByRole("button", { name: "Save", exact: true })).toHaveCount(0);

    await openDay(hers);
    await newPlan(hers, football);
    await expect(hers.locator("#plan-form-scope")).toHaveCount(0);
    await save(hers, "Schedule");
    await expect(hers.getByText(football).first()).toBeVisible();
    expect(await planOf(home, football)).toMatchObject({ participantMemberIds: [vera] });

    await hers.getByText(football).first().click();
    await expect(hers.locator("#plan-form-title")).toBeEnabled();
    await expect(hers.getByRole("button", { name: "Cancel event" })).toBeVisible();
  } finally {
    await context.close();
  }
});

test("the Agenda opens on the household and today, and keeps the mode and the date when the scope changes", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Marta");
  await addPerson(home, name);
  const date = day(8);
  for (const address of ["/", "/agenda", "/planning"]) {
    await page.goto(address);
    await expect(tab(page, "Day")).toHaveAttribute("aria-selected", "true");
    await expect(page).toHaveURL(new RegExp(`/agenda\\?date=${day()}$`));
    await expect(page.locator(".agenda-scope-pill--icon-only")).toHaveAttribute("aria-pressed", "true");
  }

  const person = page.locator(".agenda-scope-pill").filter({ hasText: name });
  const household = page.locator(".agenda-scope-pill--icon-only");
  for (const mode of ["Day", "Week", "Month"]) {
    await page.goto(`/agenda?date=${date}`);
    await tab(page, mode).click();
    await expect(tab(page, mode)).toHaveAttribute("aria-selected", "true");
    const shown = await page.locator(".agenda-date-text").textContent();

    await person.click();
    await expect(page).toHaveURL(/\/agenda\/members\//);
    await expect(tab(page, mode)).toHaveAttribute("aria-selected", "true");
    await expect(page.locator(".agenda-date-text")).toHaveText(shown!);

    await household.click();
    await expect(page).toHaveURL(/\/agenda\?/);
    await expect(tab(page, mode)).toHaveAttribute("aria-selected", "true");
    await expect(page.locator(".agenda-date-text")).toHaveText(shown!);
  }
});

test("the week starts on the first day that the household chose", async ({ page }) => {
  const home = await openHousehold(page);
  const settings = await home.send<{ name: string; primaryLanguageCode: string; firstDayOfWeek: string | null; dateFormatPreference: string | null }>(
    "GET", "/api/families/mine");
  const choose = (firstDayOfWeek: string | null) => home.send("PUT", `/api/families/${home.familyId}/settings`, { ...settings, firstDayOfWeek });
  try {
    for (const [first, index] of [["sunday", 0], ["monday", 1]] as const) {
      await choose(first);
      await page.goto(`/agenda/members/${home.memberId}?mode=week&date=${day()}`);
      const days = page.locator(".mweek-strip-day");
      await expect(days).toHaveCount(7);
      const start = new Date();
      start.setDate(start.getDate() - ((start.getDay() - index + 7) % 7));
      await expect(days.first().locator(".mweek-strip-num")).toHaveText(String(start.getDate()));
    }
  } finally {
    await choose(settings.firstDayOfWeek);
  }
});

test("a person's Agenda has their Plans and the ones for nobody in particular", async ({ page }) => {
  const home = await openHousehold(page);
  const marta = await addPerson(home, unique("Marta"));
  const [mine, everyone, hers] = [unique("Dentist"), unique("Family dinner"), unique("Yoga")];
  await schedule(home, mine, { time: "10:00", participantMemberIds: [home.memberId] });
  await schedule(home, everyone, { time: "21:00" });
  await schedule(home, hers, { time: "12:00", participantMemberIds: [marta] });

  await page.goto(`/agenda/members/${home.memberId}?date=${day()}`);

  await expect(page.getByText(mine).first()).toBeVisible();
  await expect(page.getByText(everyone).first()).toBeVisible();
  await expect(page.getByText(hers)).toHaveCount(0);
});

test("a list item in a person's Agenda is read there and changed in Lists", async ({ page }) => {
  const home = await openHousehold(page);
  const [list, item] = [unique("Shopping"), unique("Milk")];
  const { listId } = await home.send<{ listId: string }>("POST", "/api/shared-lists", { familyId: home.familyId, name: list });
  const { itemId } = await home.send<{ itemId: string }>("POST", `/api/shared-lists/${listId}/items`, { name: item });
  await home.send("PATCH", `/api/shared-lists/${listId}/items/${itemId}/temporal`, { dueDate: day() });

  await page.goto(`/agenda/members/${home.memberId}?date=${day()}`);
  await page.getByText(item).first().click();

  const detail = page.locator(".agenda-inspector-item");
  await expect(detail).toContainText(list);
  await expect(detail.locator("input, textarea, select")).toHaveCount(0);
  await detail.getByRole("button", { name: "Open in Lists" }).click();
  await expect(page).toHaveURL(new RegExp(`/lists/${listId}`));
});

test("a dated note is written on its day and read there", async ({ page }) => {
  await openHousehold(page);
  const text = unique("The boiler was serviced");
  await openDay(page, day(1));
  const notes = page.locator(".agenda-timeline-notes");
  await notes.getByRole("button").click();
  await page.locator("#agenda-timeline-note").fill(text);
  await notes.locator("button[type=submit]").click();
  await expect(notes.locator("p").filter({ hasText: text })).toBeVisible();

  await openDay(page, day(1));
  await expect(notes.locator("p").filter({ hasText: text })).toBeVisible();
  await openDay(page, day(2));
  await expect(page.getByText(text)).toHaveCount(0);
});

test("before connecting Outlook a person is told that the household will see their events", async ({ page }) => {
  await openHousehold(page);
  await page.goto("/account?tab=calendars");

  await page.getByRole("button", { name: "Connect Outlook" }).click();

  await expect(page.getByText(/shared with your household by default. You can choose a label/)).toBeVisible();
  await expect(page.getByRole("button", { name: "Authorize with Microsoft" })).toBeVisible();
});

test("a private calendar link is shown once and stops working when it is revoked", async ({ page }) => {
  const home = await openHousehold(page);
  const [label, title] = [unique("My phone"), unique("Dentist")];
  await schedule(home, title, { time: "17:00" });
  await page.goto("/account?tab=calendars");
  await page.getByLabel("Subscription name").fill(label);
  await page.getByRole("button", { name: "Create subscription" }).click();
  const field = page.getByLabel("Private calendar URL");
  const link = new URL(await field.inputValue());
  const feed = await page.request.get(link.pathname);
  expect(feed.ok()).toBe(true);
  expect(await feed.text()).toContain(title);

  await page.reload();
  const row = page.locator(".calendar-subscription-row").filter({ hasText: label });
  await expect(row).toBeVisible();
  await expect(field).toHaveCount(0);
  await row.getByRole("button", { name: "Revoke" }).click();

  await expect(row.getByText("Revoked", { exact: true })).toBeVisible();
  expect((await page.request.get(link.pathname)).status()).toBe(404);
});
