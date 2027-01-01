import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold, signInAs, type HouseholdSession } from "./household-session.fixture";

// What a person sees of Tasks. Each test checks one Structured Behaviour of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/Tasks/Behaviours.
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const today = (days = 0) => {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, "0"), String(date.getDate()).padStart(2, "0")].join("-");
};
const tasksOf = async (home: HouseholdSession) => (await home.send<{ groups: { entries: { title: string; status: string }[] }[] }>(
  "GET", `/api/families/${home.familyId}/timeline/enriched?types=Task`)).groups.flatMap((group) => group.entries);
const openDay = async (page: Page) => {
  await page.goto(`/agenda?date=${today()}`);
  await expect(page.getByRole("button", { name: "Add entry" }).first()).toBeVisible();
};
const entry = (page: Page, title: string) => page.locator(".wg-item").filter({ hasText: title }).first();

test("a person creates a task with its assignee and due date from the Agenda", async ({ page }) => {
  const home = await openHousehold(page);
  const title = unique("Water the plants");
  await page.goto(`/agenda?date=${today()}`);
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Task" }).click();
  await page.locator("#task-form-title").fill(title);
  const person = page.locator("#task-form-assignee option").nth(1);
  const [memberId] = [await person.getAttribute("value")];
  await page.locator("#task-form-assignee").selectOption(memberId);

  await page.getByRole("button", { name: "Add", exact: true }).click();

  await expect(entry(page, title)).toBeVisible();
  const { groups } = await home.send<{ groups: { entries: { title: string }[] }[] }>("GET", `/api/families/${home.familyId}/timeline/enriched?types=Task`);
  expect(groups.flatMap((group) => group.entries).find((task) => task.title === title))
    .toMatchObject({ status: "Pending", assigneeId: memberId, effectiveDate: today() });
});

test("a task with a time shows it in the Agenda and keeps it when it is edited", async ({ page }) => {
  const home = await openHousehold(page);
  const title = unique("Pick up the parcel");
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title, dueDate: today(), dueTime: "18:30" });
  await page.goto(`/agenda?date=${today()}`);
  await expect(entry(page, title).or(page.locator(".ht-row").filter({ hasText: title })).first()).toBeVisible();
  await expect(page.getByText("18:30").first()).toBeVisible();

  await page.getByText(title).first().click();
  await expect(page.locator("#task-form-time")).toHaveValue("18:30");
  const renamed = unique("Pick up the parcels");
  await page.locator("#task-form-title").fill(renamed);
  const saved = page.waitForResponse((response) => response.url().endsWith("/reschedule"));
  await page.getByRole("button", { name: "Save", exact: true }).click();
  expect((await saved).ok()).toBe(true);

  const { groups } = await home.send<{ groups: { entries: { title: string }[] }[] }>("GET", `/api/families/${home.familyId}/timeline/enriched?types=Task`);
  expect(groups.flatMap((group) => group.entries).find((task) => task.title === renamed))
    .toMatchObject({ effectiveDate: today(), effectiveTime: "18:30" });
});

test("a completed task stays on its day with less emphasis and is not edited", async ({ page }) => {
  const home = await openHousehold(page);
  const [open, done] = [unique("Iron"), unique("Hoover")];
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title: open, dueDate: today() });
  const { taskId } = await home.send<{ taskId: string }>("POST", "/api/tasks", { familyId: home.familyId, title: done, dueDate: today() });
  await home.send("POST", `/api/tasks/${taskId}/complete`);

  await page.goto(`/agenda?date=${today()}`);

  const opacity = (title: string) => entry(page, title).locator(".wg-item-title").evaluate((element) => Number(getComputedStyle(element).opacity));
  await expect(entry(page, done)).toBeVisible();
  expect(await opacity(done)).toBeLessThan(await opacity(open));
  await entry(page, done).click();
  await expect(page.locator(".agenda-inspector-item")).toBeVisible();
  await expect(page.locator("#task-form-title")).toHaveCount(0);
  await entry(page, open).click();
  await expect(page.locator("#task-form-title")).toHaveValue(open);
});

test("the mobile personal timeline aligns both classes with 17:00", async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const home = await openHousehold(page);
  const name = unique("Dance");
  const { memberId } = await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, {
    name: unique("Mira"), role: "Adult",
  });
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Members", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [memberId], time: "17:00", endTime: "18:00",
  });
  await home.send("PUT", `/api/routines/${routineId}/occurrences/${today()}/move`, { date: today(1), time: "17:00" });
  await page.goto(`/agenda/members/${memberId}?date=${today(1)}`);
  const blocks = page.locator(".ht-duration-block").filter({ hasText: name });
  await expect(blocks).toHaveCount(2);
  const start = (await page.locator('[data-slot="17:00"]').boundingBox())!;
  const end = (await page.locator('[data-slot="18:00"]').boundingBox())!;
  for (const block of await blocks.all()) {
    const bounds = (await block.boundingBox())!;
    expect(Math.abs(bounds.y - start.y)).toBeLessThan(2);
    expect(Math.abs(bounds.y + bounds.height - end.y)).toBeLessThan(2);
  }
});

test("a child is offered another time for a quiet hours reminder on a changed day", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Lesson");
  await home.send("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "10:00", reminder: { minutesBefore: 60 },
  });
  const { memberId } = await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, {
    name: unique("Leo"), role: "Child",
  });
  await signInAs(page, home, memberId);
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  await day.locator('input[type="time"]').fill("08:00");
  await expect(day.getByText(/Choose another time/)).toBeVisible({ timeout: 2500 });
  await expect(day.getByRole("checkbox")).toHaveCount(0);
});

test.describe("Spanish routine editor", () => {
  test.use({ locale: "es-ES" });
  test("a reminder rejected for an earlier occurrence is explained in Spanish", async ({ page }) => {
    const home = await openHousehold(page);
    const name = unique("Dance");
    const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
      name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
      daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "17:00", reminder: { at: "14:00" },
    });
    await home.send("PUT", `/api/routines/${routineId}/occurrences/${today(1)}/move`, { date: today(1), time: "15:00" });
    await page.route("**/api/families/mine", async route => {
      const response = await route.fetch();
      await route.fulfill({ response, json: { ...await response.json(), primaryLanguageCode: "es" } });
    });
    await page.goto(`/agenda?date=${today()}`);
    await entry(page, name).click();
    await page.locator("form").filter({ has: page.locator("#routine-form-name") }).locator('input[type="time"]').last().fill("16:00");
    await page.getByRole("button", { name: "Guardar", exact: true }).click();
    await expect(page.getByText(/Elige otra hora para el aviso/)).toBeVisible({ timeout: 2500 });
  });
});

test("both household occurrences appear in the personal day, week and month", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Dance");
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "17:00",
  });
  await home.send("PUT", `/api/routines/${routineId}/occurrences/${today()}/move`, { date: today(1), time: "18:00" });
  for (const mode of ["day", "week", "month"]) {
    await page.goto(`/agenda/members/${home.memberId}?date=${today(1)}&mode=${mode}`);
    await expect(page.locator(".wg-item").filter({ hasText: name })).toHaveCount(2, { timeout: 4000 });
  }
});

for (const [time, endTime] of [["17:00", "18:00"], ["16:00", "19:00"]]) {
  test(`both overlapping routine blocks can be selected in a personal day at ${time}`, async ({ page }) => {
    const home = await openHousehold(page);
    const name = unique("Dance");
    const { memberId } = await home.send<{ memberId: string }>("POST", `/api/families/${home.familyId}/members`, {
      name: unique("Mira"), role: "Adult",
    });
    const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
      name, familyId: home.familyId, scope: "Members", color: "#A9BCF5", frequency: "Daily",
      daysOfWeek: [], daysOfMonth: [], targetMemberIds: [memberId], time: "17:00", endTime: "18:00",
    });
    await home.send("PUT", `/api/routines/${routineId}/occurrences/${today()}/move`, { date: today(1), time, endTime });
    const url = `/agenda/members/${memberId}?date=${today(1)}`;
    const blocks = page.locator(".ht-duration-block").filter({ hasText: name });
    const selected = [];
    for (const index of [0, 1]) {
      await page.goto(url);
      await expect(blocks).toHaveCount(2);
      await blocks.nth(index).click({ timeout: 2500 });
      await page.getByText(/Change only/).click();
      selected.push(await page.getByRole("button", { name: "Undo change" }).count());
    }
    expect(selected.sort()).toEqual([0, 1]);
  });
}

test("a future replacement remains editable after its original date", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Dance");
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "17:00",
  });
  await home.send("PUT", `/api/routines/${routineId}/occurrences/${today()}/move`, { date: today(2), time: "18:00" });
  await page.route("**/api/routines?familyId=*", async route => {
    const response = await route.fetch();
    const body = await response.json();
    for (const routine of body.routines) routine.householdToday = today(1);
    await route.fulfill({ response, json: body });
  });
  await page.goto(`/agenda?date=${today(2)}`);
  await page.locator(".wg-item").filter({ hasText: name }).filter({ hasText: "18:00" }).click();
  await expect(page.getByText(/Change only/)).toBeVisible({ timeout: 2500 });
  await page.getByText(/Change only/).click();
  await expect(page.getByRole("button", { name: "Save this occurrence" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Undo change" })).toHaveCount(0);
});

test("approving two unchanged days keeps both permissions without moving either class", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Dance");
  await home.send("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "08:00", endTime: "11:00",
    reminder: { minutesBefore: 60 },
  });
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  for (const date of [today(), today(1)]) {
    await page.goto(`/agenda?date=${date}`);
    await entry(page, name).click();
    await page.getByText(/Change only/).click();
    await day.getByRole("checkbox", { name: /07:00/ }).check();
    await day.getByRole("button", { name: "Save this occurrence" }).click();
    await expect(day).toHaveCount(0);
  }
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  await expect(day.getByText(/It is sent on 07:00/)).toBeVisible({ timeout: 2500 });
  await expect(day.getByRole("checkbox")).toHaveCount(0);
  await expect(day.getByRole("button", { name: "Undo change" })).toHaveCount(0);
});

test("the first approved day still shows its own reminder after approving a second", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Dance");
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "10:00", endTime: "11:00",
    reminder: { minutesBefore: 60 },
  });
  for (const date of [today(), today(1)]) {
    await home.send("PUT", `/api/routines/${routineId}/occurrences/${date}/move`, {
      date, time: "08:00", endTime: "11:00", atItsOwnTime: true,
    });
  }
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  await expect(day.getByText(/It is sent on 07:00/)).toBeVisible({ timeout: 2500 });
  await expect(day.getByText(/21:55/)).toHaveCount(0);
  await expect(day.getByRole("checkbox")).toHaveCount(0);
  await day.locator('input[type="time"]').last().fill("11:30");
  await day.getByRole("button", { name: "Save this occurrence" }).click();
  await expect(day).toHaveCount(0);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  await expect(day.getByText(/It is sent on 07:00/)).toBeVisible();
  await expect(day.getByRole("checkbox")).toHaveCount(0);
});

test("an adult approves quiet hours for just the moved day", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Lesson");
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "10:00", reminder: { minutesBefore: 60 },
  });
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  await day.locator('input[type="time"]').fill("08:00");
  await day.getByRole("checkbox", { name: /07:00/ }).check({ timeout: 2500 });
  await day.getByRole("button", { name: "Save this occurrence" }).click();
  await expect(entry(page, name)).toContainText("08:00");
  const result = await home.send<{ routines: { routineId: string; reminder: unknown }[] }>(
    "GET", `/api/routines?familyId=${home.familyId}`);
  expect(result.routines.find(r => r.routineId === routineId)?.reminder).toMatchObject({
    minutesBefore: 60, atItsOwnTime: true, ownTimeDate: today(),
  });
});

test("renaming a routine keeps the quiet hours exception on a moved day", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Reading");
  const request = {
    name, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "10:00", reminder: { minutesBefore: 60 },
  };
  const { routineId } = await home.send<{ routineId: string }>("POST", "/api/routines", { ...request, familyId: home.familyId });
  await home.send("PUT", `/api/routines/${routineId}/occurrences/${today(1)}/move`, { date: today(1), time: "08:00" });
  const reminder = { minutesBefore: 60, atItsOwnTime: true, ownTimeDate: today(1) };
  await home.send("PUT", `/api/routines/${routineId}`, { ...request, reminder });
  await openDay(page);
  await entry(page, name).click();
  await page.locator("#routine-form-name").fill(unique("Reading aloud"));
  const saved = page.waitForResponse(response => response.url().endsWith(`/api/routines/${routineId}`) &&
    response.request().method() === "PUT");
  await page.getByRole("button", { name: "Save", exact: true }).click();
  expect((await saved).ok()).toBe(true);
  const result = await home.send<{ routines: { routineId: string; reminder: unknown }[] }>(
    "GET", `/api/routines?familyId=${home.familyId}`);
  expect(result.routines.find(r => r.routineId === routineId)?.reminder).toMatchObject(reminder);
});

test("moving an approved reminder to another hour shows the quiet hours warning", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Lesson");
  await home.send("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "08:00",
    reminder: { minutesBefore: 60, atItsOwnTime: true, ownTimeDate: today() },
  });
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  await day.locator('input[type="time"]').fill("06:00");
  await expect(day.getByText(/05:00.*21:55/)).toBeVisible({ timeout: 2500 });
});

test("a person moves one occurrence onto another and undoes only that change", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Dance");
  await home.send("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
    daysOfWeek: [], daysOfMonth: [], targetMemberIds: [], time: "17:00", reminder: { at: "16:00" },
  });
  await openDay(page);
  await entry(page, name).click();
  await page.getByText(/Change only/).click();
  await page.getByLabel("New date").fill(today(1));
  const day = page.locator("details").filter({ hasText: "Save this occurrence" });
  await day.locator('input[type="time"]').fill("15:00");
  await expect(day.getByText(/Choose another reminder time/)).toBeVisible();
  await day.locator('input[type="time"]').fill("18:00");
  await day.getByRole("button", { name: "Save this occurrence" }).click();
  await expect(entry(page, name)).toHaveCount(0);

  await page.goto(`/agenda?date=${today(1)}`);
  const entries = page.locator(".wg-item").filter({ hasText: name });
  await expect(entries).toHaveCount(2);
  await entries.filter({ hasText: "18:00" }).click();
  await page.getByText(/Change only/).click();
  await page.getByRole("button", { name: "Undo change" }).click();
  await expect(entries).toHaveCount(1);
  await expect(entries).toContainText("17:00");
  await openDay(page);
  await expect(entry(page, name)).toContainText("17:00");
});

test("a routine cannot be saved while its quiet hours preview is pending", async ({ page }) => {
  await openHousehold(page);
  await openDay(page);
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Routine" }).click();
  await page.locator("#routine-form-name").fill(unique("Reading"));
  await page.locator("#routine-form-frequency").selectOption("Daily");
  await page.locator("#routine-form-time").fill("10:00");
  await page.getByRole("checkbox", { name: "Remind me" }).check();

  let release!: () => void;
  const waiting = new Promise<void>(resolve => { release = resolve; });
  await page.route("**/api/routines/reminder-time?*", async route => {
    await waiting;
    await route.fulfill({ json: { inQuietHours: true, fallsAt: "07:00", sentAt: "08:00", daysBefore: 0, canChooseOwnTime: true } });
  });
  const requested = page.waitForRequest("**/api/routines/reminder-time?*");
  await page.getByLabel("Reminder time").fill("07:00");
  await requested;
  const save = page.getByRole("button", { name: "Save", exact: true });
  try {
    await expect(save).toBeDisabled({ timeout: 1000 });
  } finally {
    release();
  }
  await expect(page.getByText(/08:00.*On the day/)).toBeVisible();
  await expect(page.getByRole("checkbox", { name: /07:00/ })).toBeVisible();
  await expect(save).toBeEnabled();
});

test("a routine on day 31 asks whether to use the last day of the month", async ({ page }) => {
  const home = await openHousehold(page);
  const routine = async (name: string) => (await home.send<{ routines: { name: string; daysOfMonth: number[]; lastDayOfMonth: boolean }[] }>(
    "GET", `/api/routines?familyId=${home.familyId}`)).routines.find((entry) => entry.name === name);
  const start = async (name: string, days: string) => {
    await page.goto(`/agenda?date=${today()}`);
    await page.getByRole("button", { name: "Add entry" }).first().click();
    await page.locator(".planning-choice-card").filter({ hasText: "Routine" }).click();
    await page.locator("#routine-form-name").fill(name);
    await page.locator("#routine-form-frequency").selectOption("Monthly");
    await page.locator("#routine-form-days-of-month").fill(days);
  };
  const save = page.getByRole("button", { name: "Save", exact: true });
  const question = page.getByRole("group", { name: /Day 31 does not come every time/ });
  const saved = () => page.waitForResponse((response) => response.url().endsWith("/api/routines") && response.request().method() === "POST");

  const [last, only] = [unique("Pay the rent"), unique("Read the meter")];
  await start(last, "1, 31");
  await expect(question).toBeVisible();
  await save.click();
  await expect(page.locator("#routine-form-name")).toBeVisible();
  expect(await routine(last)).toBeUndefined();
  await question.getByLabel("On the last day of the month").click();
  await expect(question).toHaveCount(0);
  await expect(page.locator("#routine-form-days-of-month")).toHaveValue("1");
  await expect(page.getByLabel("Last day of the month")).toBeChecked();
  let response = saved();
  await save.click();
  await response;
  expect(await routine(last)).toMatchObject({ daysOfMonth: [1], lastDayOfMonth: true });

  await start(only, "31");
  await question.getByLabel(/^Only on day 31/).check();
  response = saved();
  await save.click();
  await response;
  expect(await routine(only)).toMatchObject({ daysOfMonth: [31], lastDayOfMonth: false });
});

for (const [device, size] of Object.entries({ desktop: { width: 1280, height: 800 }, phone: { width: 390, height: 844 } })) {
  test(`on a ${device} a person completes and cancels tasks from the Agenda`, async ({ page }) => {
    await page.setViewportSize(size);
    const home = await openHousehold(page);
    const [done, dropped] = [unique("Iron"), unique("Hoover")];
    for (const title of [done, dropped]) await home.send("POST", "/api/tasks", { familyId: home.familyId, title, dueDate: today() });
    const status = async (title: string) => (await tasksOf(home)).find((task) => task.title === title)?.status;
    await openDay(page);

    await entry(page, done).click();
    await page.getByRole("button", { name: "Mark done" }).click();
    await expect(page.locator("#task-form-title")).toHaveCount(0);
    expect(await status(done)).toBe("Completed");

    await openDay(page);
    await entry(page, dropped).click();
    page.once("dialog", (dialog) => void dialog.dismiss());
    await page.getByRole("button", { name: "Cancel task" }).click();
    await expect(page.locator("#task-form-title")).toHaveValue(dropped);
    expect(await status(dropped)).toBe("Pending");
    page.once("dialog", (dialog) => void dialog.accept());
    await page.getByRole("button", { name: "Cancel task" }).click();
    await expect(page.locator("#task-form-title")).toHaveCount(0);
    expect(await status(dropped)).toBe("Cancelled");
    await expect(entry(page, dropped)).toHaveCount(0);
  });

  test(`on a ${device} a person pauses a routine from the Agenda, finds it and resumes it`, async ({ page }) => {
    await page.setViewportSize(size);
    const home = await openHousehold(page);
    const name = unique("Feed the cat");
    await home.send("POST", "/api/routines", {
      name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily",
      daysOfWeek: [], daysOfMonth: [], targetMemberIds: [],
    });
    await openDay(page);

    await entry(page, name).click();
    await page.getByRole("button", { name: "Pause", exact: true }).click();
    await expect(page.locator("#routine-form-name")).toHaveCount(0);
    await expect(entry(page, name)).toHaveCount(0);

    await page.getByRole("button", { name: /Paused routines/ }).click();
    await page.getByRole("button", { name, exact: true }).click();
    await page.getByRole("button", { name: "Resume", exact: true }).click();
    await expect(page.locator("#routine-form-name")).toHaveCount(0);
    await expect(entry(page, name)).toBeVisible();
  });
}

test("a pending task of an earlier week comes first today, for whoever has it", async ({ page }) => {
  const home = await openHousehold(page);
  const [late, current] = [unique("Renew the passport"), unique("Buy a bulb")];
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title: current, dueDate: today() });
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title: late, dueDate: today(-20) });
  await openDay(page);

  await expect(entry(page, late)).toHaveClass(/wg-item--overdue/);
  const titles = await page.locator(".wg-item").allInnerTexts();
  expect(titles.findIndex((text) => text.includes(late))).toBeLessThan(titles.findIndex((text) => text.includes(current)));

  await page.goto(`/agenda?date=${today(1)}`);
  await expect(page.locator(".agenda-canvas")).toBeVisible();
  await page.waitForLoadState("networkidle");
  await expect(entry(page, late)).toHaveCount(0);
});

test("a task shows its description and its colour when a person opens it", async ({ page }) => {
  const home = await openHousehold(page);
  const title = unique("Water the plants");
  await openDay(page);
  await page.getByRole("button", { name: "Add entry" }).first().click();
  await page.locator(".planning-choice-card").filter({ hasText: "Task" }).click();
  await page.locator("#task-form-title").fill(title);
  await page.locator("#task-form-description").fill("Only the ones on the balcony");
  await page.locator("#task-form-color").fill("#2f855a");
  await page.getByRole("button", { name: "Add", exact: true }).click();

  await entry(page, title).click();
  await expect(page.locator("#task-form-description")).toHaveValue("Only the ones on the balcony");
  await expect(page.locator("#task-form-color")).toHaveValue(/^#2f855a$/i);
  expect((await tasksOf(home)).find((task) => task.title === title)).toMatchObject({ description: "Only the ones on the balcony" });
});

test("the description and the Area of a pending task can be changed", async ({ page }) => {
  const home = await openHousehold(page);
  const area = unique("Garden");
  const { responsibilityDomainId } = await home.send<{ responsibilityDomainId: string }>("POST", "/api/responsibility-domains",
    { familyId: home.familyId, name: area, color: "#2F855A" });
  const title = unique("Water the plants");
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title, description: "All of them", dueDate: today() });
  await openDay(page);

  await entry(page, title).click();
  await expect(page.locator("#task-form-description")).toHaveValue("All of them");
  await page.locator("#task-form-description").fill("Only the balcony");
  await page.locator("#task-form-area").selectOption({ label: area });
  const saved = page.waitForResponse((response) => response.url().endsWith("/reschedule"));
  await page.getByRole("button", { name: "Save", exact: true }).click();
  expect((await saved).ok()).toBe(true);
  expect((await tasksOf(home)).find((task) => task.title === title)).toMatchObject({ description: "Only the balcony", areaId: responsibilityDomainId });

  await openDay(page);
  await entry(page, title).click();
  await expect(page.locator("#task-form-description")).toHaveValue("Only the balcony");
  await expect(page.locator("#task-form-area")).toHaveValue(responsibilityDomainId);
});

test("a person pauses a routine until a date and sees when it comes back", async ({ page }) => {
  const home = await openHousehold(page);
  const name = unique("Walk the dog");
  await home.send("POST", "/api/routines", {
    name, familyId: home.familyId, scope: "Household", color: "#A9BCF5", frequency: "Daily", daysOfWeek: [], daysOfMonth: [], targetMemberIds: [],
  });
  await openDay(page);

  await entry(page, name).click();
  await page.locator("#routine-form-pause-until").fill(today(2));
  await page.getByRole("button", { name: "Pause", exact: true }).click();
  await expect(entry(page, name)).toHaveCount(0);

  await page.getByRole("button", { name: /Paused routines/ }).click();
  await expect(page.locator(".agenda-paused__row").filter({ hasText: name })).toContainText("Paused until");
  await page.goto(`/agenda?date=${today(1)}`);
  await expect(page.getByRole("button", { name: /Paused routines/ })).toBeVisible();
  await expect(entry(page, name)).toHaveCount(0);
  await page.goto(`/agenda?date=${today(2)}`);
  await expect(entry(page, name)).toBeVisible();
});
