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
