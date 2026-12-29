import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold } from "./household-session.fixture";

// What a person sees of Tasks. Each test checks one Structured Behaviour of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/Tasks/Behaviours.
const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const today = () => {
  const date = new Date();
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, "0"), String(date.getDate()).padStart(2, "0")].join("-");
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
