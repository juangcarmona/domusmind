import { randomUUID } from "node:crypto";
import { expect, test, type Locator, type Page } from "@playwright/test";
import { openHousehold, type HouseholdSession } from "./household-session.fixture";

// What a person sees of Lists. Each test checks one Structured Behaviour of the product model.
// The rules and refusals are checked through the API, in tests/backend/DomusMind.Api.Tests/Lists/Behaviours.
const PHONE = { width: 390, height: 844 };
const FIELDS = ["#li-due", "#li-reminder", "#li-repeat", "#li-qty", "#li-note"];

const unique = (name: string) => `${name} ${randomUUID().slice(0, 8)}`;
const localDate = (days: number) => {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, "0"), String(date.getDate()).padStart(2, "0")].join("-");
};
const row = (page: Page, name: string) => page.locator(".li-row").filter({ hasText: name });
const height = async (locator: Locator) => (await locator.boundingBox())!.height;

async function newList(home: HouseholdSession, name: string, linkedPlanId?: string) {
  const { listId } = await home.send<{ listId: string }>("POST", "/api/shared-lists", { familyId: home.familyId, name, linkedPlanId });
  const add = async (item: string, timing?: { dueDate?: string; reminder?: string; repeat?: string }) => {
    const { itemId } = await home.send<{ itemId: string }>("POST", `/api/shared-lists/${listId}/items`, { name: item });
    if (timing) await home.send("PATCH", `/api/shared-lists/${listId}/items/${itemId}/temporal`, timing);
    return itemId;
  };
  const check = (itemId: string) => home.send("POST", `/api/shared-lists/${listId}/items/${itemId}/toggle`, {});
  const open = () => home.send<{ isArchived: boolean; items: unknown[] }>("GET", `/api/shared-lists/${listId}`);
  return { listId, name, add, check, open };
}

test("several items can be captured in a row without interruption", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Shopping"));
  await page.goto(`/lists/${list.listId}`);

  await page.getByRole("textbox", { name: "Add item" }).click();
  for (const name of ["Milk", "Bread", "Eggs"]) {
    await page.keyboard.type(name);
    await page.keyboard.press("Enter");
    await expect(row(page, name)).toBeVisible();
    await expect(page.getByRole("dialog")).toHaveCount(0);
  }

  await expect(page.locator(".li-row__name")).toHaveText(["Milk", "Bread", "Eggs"]);
});

test("a list shows its unchecked items first and collapses the completed ones", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Shopping"));
  await list.check(await list.add("Milk"));
  await list.add("Bread");
  await list.check(await list.add("Eggs"));
  await list.add("Apples");
  await list.add("Rice");

  await page.goto(`/lists/${list.listId}`);
  await expect(page.locator(".li-row__name")).toHaveText(["Bread", "Apples", "Rice"]);
  await page.getByRole("button", { name: /completed \(2\)/i }).click();

  await expect(page.locator(".li-row__name")).toHaveText(["Bread", "Apples", "Rice", "Milk", "Eggs"]);
});

test("a checked item is struck through and stands out less", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Shopping"));
  await list.check(await list.add("Milk"));
  await list.add("Bread");

  await page.goto(`/lists/${list.listId}`);
  await page.getByRole("button", { name: /completed \(1\)/i }).click();

  await expect(row(page, "Milk").locator(".li-row__name")).toHaveCSS("text-decoration-line", "line-through");
  await expect(row(page, "Bread").locator(".li-row__name")).toHaveCSS("text-decoration-line", "none");
  const opacity = (name: string) => row(page, name).evaluate((element) => Number(getComputedStyle(element).opacity));
  expect(await opacity("Milk")).toBeLessThan(await opacity("Bread"));
});

test("a row shows the state of its item without growing", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Shopping"));
  const item = await list.add("Pay the school trip", { dueDate: localDate(-3), reminder: new Date(Date.now() + 3_600_000).toISOString() });
  await home.send("PATCH", `/api/shared-lists/${list.listId}/items/${item}/importance`, { importance: true });
  await list.add("Bread");

  await page.goto(`/lists/${list.listId}`);
  const full = row(page, "Pay the school trip");
  const plain = row(page, "Bread");

  await expect(full.getByRole("button", { name: "Remove importance" })).toHaveText("★");
  await expect(plain.getByRole("button", { name: "Mark as important" })).toHaveText("☆");
  const colour = (locator: Locator) => locator.evaluate((element) => getComputedStyle(element).color);
  await expect(full.locator(".li-row__date")).toBeVisible();
  expect(await colour(full.locator(".li-row__date"))).not.toBe(await colour(full.locator(".li-row__name")));
  await expect(full.getByRole("img", { name: /^Reminder/ })).toBeVisible();
  await expect(plain.locator(".li-row__date")).toHaveCount(0);
  await expect(plain.getByRole("img", { name: /^Reminder/ })).toHaveCount(0);
  expect(await height(full)).toBeCloseTo(await height(plain), 0);
});

test("the order can be changed by dragging when some items are completed", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Shopping"));
  await list.check(await list.add("Milk"));
  for (const name of ["Bread", "Apples", "Rice"]) await list.add(name);
  await page.goto(`/lists/${list.listId}`);

  const saved = page.waitForResponse((response) => response.url().endsWith("/items/order"));
  await row(page, "Bread").getByRole("button", { name: "Drag to reorder" }).hover();
  await page.mouse.down();
  const target = (await row(page, "Rice").boundingBox())!;
  await page.mouse.move(target.x + 40, target.y + target.height / 2, { steps: 10 });
  await page.mouse.up();
  expect((await saved).status()).toBe(204);
  await page.reload();

  await expect(page.locator(".li-row__name")).toHaveText(["Apples", "Rice", "Bread"]);
});

test("on a desktop an item opens beside its list", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Shopping"));
  await list.add("Milk");
  await page.goto(`/lists/${list.listId}`);

  await row(page, "Milk").locator(".li-row__name").click();

  const inspector = page.locator(".li-inspector");
  await expect(inspector.getByRole("textbox", { name: "Item name" })).toHaveValue("Milk");
  await expect(inspector.getByRole("button", { name: "Mark complete" })).toBeVisible();
  await expect(inspector.getByRole("button", { name: "Mark as important" })).toBeVisible();
  for (const field of FIELDS) await expect(inspector.locator(field)).toBeVisible();
  await expect(inspector.getByRole("button", { name: "Delete item" })).toBeVisible();
  await expect(page.locator(".list-switcher-pane").getByText(list.name)).toBeVisible();
  await expect(row(page, "Milk")).toBeVisible();
  await expect(page.getByRole("dialog")).toHaveCount(0);
  await expect(page).toHaveURL(new RegExp(`/lists/${list.listId}`));
});

test("on a phone the lists open in a drawer and an item opens over its list", async ({ page }) => {
  await page.setViewportSize(PHONE);
  const home = await openHousehold(page);
  const other = await newList(home, unique("Camping"));
  const list = await newList(home, unique("Shopping"));
  await list.add("Milk");
  await page.goto(`/lists/${list.listId}`);

  await page.locator(".lists-mobile-header__trigger").click();
  const drawer = page.getByRole("dialog");
  await expect(drawer.getByRole("button", { name: new RegExp(other.name) })).toBeVisible();
  await drawer.getByRole("button", { name: new RegExp(list.name) }).click();
  await expect(drawer).toHaveCount(0);
  await row(page, "Milk").locator(".li-row__name").click();

  const sheet = page.getByRole("dialog");
  await expect(sheet.getByRole("textbox", { name: "Item name" })).toHaveValue("Milk");
  await expect(sheet.getByRole("button", { name: "Mark complete" })).toBeVisible();
  await expect(sheet.getByRole("button", { name: "Mark as important" })).toBeVisible();
  for (const field of FIELDS) await expect(sheet.locator(field)).toBeAttached();
  await expect(sheet.getByRole("button", { name: "Delete item" })).toBeAttached();
  const box = (await sheet.boundingBox())!;
  expect(box.y + box.height).toBeGreaterThanOrEqual(PHONE.height - 1);
});

test("an item due today appears in the Agenda with its list and is told apart from a task and a Plan", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Shopping"));
  const [item, task, plan] = [unique("Milk"), unique("Iron"), unique("Dentist")];
  await list.add(item, { dueDate: localDate(0) });
  await home.send("POST", "/api/tasks", { familyId: home.familyId, title: task, dueDate: localDate(0) });
  await home.send("POST", "/api/events", { familyId: home.familyId, title: plan, date: localDate(0), time: "17:00", participantMemberIds: [] });

  await page.goto(`/agenda?date=${localDate(0)}`);

  const entry = (title: string) => page.locator(".wg-item").filter({ hasText: title }).first();
  await expect(entry(item).locator(".wg-item-readonly-cue")).toHaveText("List");
  const look = (title: string) => entry(title).evaluate((element) => element.className);
  expect(await look(item)).not.toBe(await look(task));
  expect(await look(item)).not.toBe(await look(plan));
});

test("a checked item stays in the Agenda, less prominent, until its timing is cleared", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Shopping"));
  const [done, pending] = [unique("Milk"), unique("Bread")];
  const item = await list.add(done, { dueDate: localDate(0) });
  await list.add(pending, { dueDate: localDate(0) });
  await list.check(item);

  await page.goto(`/agenda?date=${localDate(0)}`);
  const entry = (title: string) => page.locator(".wg-item").filter({ hasText: title }).first();
  const opacity = (title: string) => entry(title).locator(".wg-item-title").evaluate((element) => Number(getComputedStyle(element).opacity));
  await expect(entry(done)).toBeVisible();
  expect(await opacity(done)).toBeLessThan(await opacity(pending));

  await home.send("DELETE", `/api/shared-lists/${list.listId}/items/${item}/temporal`);
  await page.reload();
  await expect(entry(pending)).toBeVisible();
  await expect(entry(done)).toHaveCount(0);
});

test("a list item in the Agenda is read there and opens in its list", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Shopping"));
  const item = unique("Milk");
  await list.add(item, { dueDate: localDate(0) });
  await page.goto(`/agenda?date=${localDate(0)}`);

  await page.locator(".wg-item").filter({ hasText: item }).first().click();
  const detail = page.locator(".agenda-inspector-item");
  await expect(page.getByText(item).last()).toBeVisible();
  await expect(detail).toContainText(localDate(0));
  await expect(detail).toContainText("Unchecked");
  await expect(detail).toContainText(list.name);
  await expect(detail.locator("input, textarea, select")).toHaveCount(0);
  await expect(detail.getByRole("button")).toHaveCount(1);
  await detail.getByRole("button", { name: "Open in Lists" }).click();

  await expect(page).toHaveURL(new RegExp(`/lists/${list.listId}`));
  await expect(row(page, item)).toBeVisible();
});

test("a Plan shows the name of its list and how much is left, and opens it", async ({ page }) => {
  const home = await openHousehold(page);
  const trip = unique("Beach trip");
  const { calendarEventId } = await home.send<{ calendarEventId: string }>("POST", "/api/events",
    { familyId: home.familyId, title: trip, date: localDate(0), time: "10:00", participantMemberIds: [] });
  const list = await newList(home, unique("Packing"), calendarEventId);
  for (const name of ["Towels", "Sunscreen", "Water", "Umbrella"]) await list.add(name);
  await list.check(await list.add("Tickets"));

  await page.goto(`/agenda?date=${localDate(0)}`);
  await expect(page.getByText(trip).first()).toBeVisible();
  const cue = page.getByRole("button", { name: `Open ${list.name}, 4 left`, exact: true });

  await expect(cue).toHaveText(`${list.name} · 4`);
  for (const name of ["Towels", "Sunscreen", "Water", "Umbrella", "Tickets"]) await expect(page.getByText(name, { exact: true })).toHaveCount(0);
  await cue.click();
  await expect(page).toHaveURL(new RegExp(`/lists/${list.listId}`));
});

const switcher = (page: Page) => page.locator(".list-switcher-pane");
const activeLists = (page: Page) => switcher(page).getByRole("listbox", { name: "Lists" });
const archive = (page: Page) => switcher(page).locator(".lists-archived");

async function chooseOption(page: Page, name: string) {
  await page.getByRole("button", { name: "List options" }).click();
  await page.locator(".lists-options-dropdown").getByRole("button", { name }).click();
}

test("a list that a person archives leaves the active lists with its items intact", async ({ page }) => {
  const list = await newList(await openHousehold(page), unique("Camping"));
  await list.check(await list.add("Tent"));
  await list.add("Torch");
  const before = await list.open();
  await page.goto(`/lists/${list.listId}`);
  await expect(activeLists(page).getByText(list.name)).toBeVisible();

  await chooseOption(page, "Archive list");

  await expect(page.getByText("This list is archived. Restore it to change its items.")).toBeVisible();
  await expect(activeLists(page).getByText(list.name)).toHaveCount(0);
  expect(await list.open()).toEqual({ ...before, isArchived: true });
  await page.reload();
  await expect(row(page, "Torch")).toBeVisible();
  await expect(activeLists(page).getByText(list.name)).toHaveCount(0);
});

test("an archived list is found in the archive and comes back unchanged when it is restored", async ({ page }) => {
  const home = await openHousehold(page);
  const other = await newList(home, unique("Shopping"));
  const list = await newList(home, unique("Camping"));
  await list.check(await list.add("Tent"));
  await list.add("Torch", { dueDate: localDate(3) });
  const before = await list.open();
  await home.send("POST", `/api/shared-lists/${list.listId}/archive`);
  await page.goto(`/lists/${other.listId}`);
  await expect(activeLists(page).getByText(other.name)).toBeVisible();
  await expect(switcher(page).getByText(list.name)).toHaveCount(0);

  await archive(page).getByRole("button", { name: "Archived" }).click();
  await expect(archive(page).getByText(other.name)).toHaveCount(0);
  await archive(page).getByRole("button", { name: list.name }).click();
  await expect(row(page, "Torch")).toBeVisible();
  await page.getByRole("button", { name: "Restore list" }).click();

  await expect(activeLists(page).getByText(list.name)).toBeVisible();
  await expect(archive(page).getByText(list.name)).toHaveCount(0);
  await expect(page.getByText("This list is archived.")).toHaveCount(0);
  expect(await list.open()).toEqual(before);
  await page.getByRole("textbox", { name: "Add item" }).fill("Map");
  await page.keyboard.press("Enter");
  await expect(row(page, "Map")).toBeVisible();
});

test("an archived list offers no way to change its items", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Camping"));
  await list.check(await list.add("Tent"));
  await list.add("Torch");
  await home.send("POST", `/api/shared-lists/${list.listId}/archive`);
  await page.goto(`/lists/${list.listId}`);
  await expect(page.getByText("This list is archived. Restore it to change its items.")).toBeVisible();

  await expect(page.getByRole("textbox", { name: "Add item" })).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Drag to reorder" })).toHaveCount(0);
  await page.getByRole("button", { name: /completed \(1\)/i }).click();
  for (const view of ["list", "grid"]) {
    if (view === "grid") await page.getByTitle("View as grid").click();
    for (const name of ["Tent", "Torch"]) {
      await expect(row(page, name).locator(".li-row__check")).toBeDisabled();
      await expect(row(page, name).locator(".li-row__star")).toBeDisabled();
      const details = row(page, name).getByRole("button", { name, exact: true });
      await expect(details).toBeEnabled();
      await details.focus();
      await page.keyboard.press(name === "Tent" ? "Enter" : "Space");
      await expect(page.locator(".li-inspector").getByRole("textbox", { name: "Item name" })).toHaveValue(name);
    }
  }

  const inspector = page.locator(".li-inspector");
  await expect(inspector.getByRole("textbox", { name: "Item name" })).toHaveValue("Torch");
  await expect(inspector.getByRole("textbox", { name: "Item name" })).toBeDisabled();
  for (const name of ["Mark complete", "Mark as important"]) await expect(inspector.getByRole("button", { name })).toBeDisabled();
  for (const field of FIELDS) await expect(inspector.locator(field)).toBeDisabled();
  await expect(inspector.getByRole("button", { name: "Delete item" })).toHaveCount(0);
});

test("the Agenda shows nothing of an archived list until it is restored", async ({ page }) => {
  const home = await openHousehold(page);
  const trip = unique("Beach trip");
  const { calendarEventId } = await home.send<{ calendarEventId: string }>("POST", "/api/events",
    { familyId: home.familyId, title: trip, date: localDate(0), time: "10:00", participantMemberIds: [] });
  const list = await newList(home, unique("Packing"), calendarEventId);
  const passport = unique("Passport");
  await list.add(passport, { dueDate: localDate(0) });
  const cue = page.getByRole("button", { name: `Open ${list.name}, 1 left`, exact: true });
  const item = page.locator(".wg-item").filter({ hasText: passport });
  const openAgenda = async () => {
    await page.goto(`/agenda?date=${localDate(0)}`);
    await expect(page.getByText(trip).first()).toBeVisible();
    await page.waitForLoadState("networkidle");
  };
  await openAgenda();
  await expect(cue).toBeVisible();
  await expect(item).toBeVisible();

  await home.send("POST", `/api/shared-lists/${list.listId}/archive`);
  await openAgenda();
  await expect(item).toHaveCount(0);
  await expect(cue).toHaveCount(0);
  expect(await list.open()).toMatchObject({ linkedEntityId: calendarEventId });

  await home.send("POST", `/api/shared-lists/${list.listId}/restore`);
  await openAgenda();
  await expect(cue).toBeVisible();
  await expect(item).toBeVisible();
});

test("a list that another person archives becomes read-only while it is open", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Camping"));
  await list.add("Torch");
  const stream = page.waitForResponse((response) => response.url().endsWith(`/${list.listId}/events`));
  await page.goto(`/lists/${list.listId}`);
  await stream;
  await expect(page.getByRole("textbox", { name: "Add item" })).toBeVisible();

  await home.send("POST", `/api/shared-lists/${list.listId}/archive`);

  await expect(page.getByText("This list is archived. Restore it to change its items.")).toBeVisible();
  await expect(page.getByRole("textbox", { name: "Add item" })).toHaveCount(0);
  await expect(activeLists(page).getByText(list.name)).toHaveCount(0);
});

test("deleting a list is apart from archiving it, says that it is permanent and also works from the archive", async ({ page }) => {
  const home = await openHousehold(page);
  const other = await newList(home, unique("Shopping"));
  const list = await newList(home, unique("Camping"));
  await list.add("Torch");
  await page.goto(`/lists/${list.listId}`);
  const messages: string[] = [];

  page.once("dialog", (dialog) => { messages.push(dialog.message()); void dialog.dismiss(); });
  await page.getByRole("button", { name: "List options" }).click();
  await expect(page.locator(".lists-options-dropdown").getByRole("button")).toHaveText(["Rename list", "Archive list", "Delete list"]);
  await page.locator(".lists-options-dropdown").getByRole("button", { name: "Delete list" }).click();
  expect(messages).toEqual([`Delete “${list.name}”? This cannot be undone.`]);
  await expect(row(page, "Torch")).toBeVisible();
  await expect(activeLists(page).getByText(list.name)).toBeVisible();

  await chooseOption(page, "Archive list");
  await archive(page).getByRole("button", { name: "Archived" }).click();
  await expect(archive(page).getByText(list.name)).toBeVisible();
  page.once("dialog", (dialog) => void dialog.accept());
  await chooseOption(page, "Delete list");
  await expect(archive(page).getByText(list.name)).toHaveCount(0);
  await expect(activeLists(page).getByText(list.name)).toHaveCount(0);
  await expect(activeLists(page).getByText(other.name)).toBeVisible();
  const gone = await page.request.get(`/api/shared-lists/${list.listId}`, {
    headers: { Authorization: `Bearer ${await page.evaluate(() => localStorage.getItem("dm_access_token"))}` },
  });
  expect(gone.status()).toBe(404);
});

test("on a phone a list is archived, found and restored", async ({ page }) => {
  await page.setViewportSize(PHONE);
  const home = await openHousehold(page);
  const other = await newList(home, unique("Shopping"));
  const list = await newList(home, unique("Camping"));
  await list.add("Torch");
  await page.goto(`/lists/${list.listId}`);

  await chooseOption(page, "Archive list");
  await expect(page.getByText("This list is archived. Restore it to change its items.")).toBeVisible();
  await expect(page.getByRole("button", { name: "Add item" })).toHaveCount(0);
  await page.locator(".lists-mobile-header__trigger").click();
  const drawer = page.getByRole("dialog");
  await drawer.getByRole("button", { name: new RegExp(other.name) }).click();
  await expect(page.locator(".lists-mobile-header__name")).toHaveText(other.name);

  await page.locator(".lists-mobile-header__trigger").click();
  await expect(drawer.getByText(list.name)).toHaveCount(0);
  await drawer.getByRole("button", { name: "Archived" }).click();
  await drawer.getByRole("button", { name: list.name }).click();
  await expect(page.locator(".lists-mobile-header__name")).toHaveText(list.name);
  await page.getByRole("button", { name: "Restore list" }).click();

  await expect(page.getByRole("button", { name: "Add item" })).toBeVisible();
  await page.locator(".lists-mobile-header__trigger").click();
  await expect(drawer.getByRole("button", { name: list.name })).toBeVisible();
});

test("lists can be deleted one after another, and a deletion that fails says so", async ({ page }) => {
  const home = await openHousehold(page);
  const first = await newList(home, unique("Camping"));
  const second = await newList(home, unique("Shopping"));
  page.on("dialog", (dialog) => void dialog.accept());
  await page.goto(`/lists/${first.listId}`);
  await chooseOption(page, "Delete list");
  await expect(activeLists(page).getByText(first.name)).toHaveCount(0);

  await activeLists(page).getByText(second.name).click();
  const refuse = `**/api/shared-lists/${second.listId}`;
  await page.route(refuse, (route) => route.request().method() === "DELETE" ? route.fulfill({ status: 500 }) : route.fallback());
  await chooseOption(page, "Delete list");
  await expect(page.getByRole("alert")).toHaveText("Could not delete the list");
  await expect(activeLists(page).getByText(second.name)).toBeVisible();

  await page.unroute(refuse);
  await chooseOption(page, "Delete list");
  await expect(activeLists(page).getByText(second.name)).toHaveCount(0);
});

test("on a phone a list is renamed and deleted from its options", async ({ page }) => {
  await page.setViewportSize(PHONE);
  const home = await openHousehold(page);
  const list = await newList(home, unique("Shoping"));
  await page.goto(`/lists/${list.listId}`);

  await chooseOption(page, "Rename list");
  const renamed = unique("Shopping");
  await page.getByRole("textbox", { name: "Rename list" }).fill(renamed);
  await page.keyboard.press("Enter");
  await expect(page.locator(".lists-mobile-header__name")).toHaveText(renamed);
  expect(await list.open()).toMatchObject({ name: renamed });

  page.once("dialog", (dialog) => void dialog.accept());
  await chooseOption(page, "Delete list");
  await expect(page.locator(".lists-mobile-header__name")).not.toHaveText(renamed);
  await page.locator(".lists-mobile-header__trigger").click();
  await expect(page.getByRole("dialog").getByText(renamed)).toHaveCount(0);
});

test("an item that repeats on day 31 asks whether to use the last day of the month", async ({ page }) => {
  const home = await openHousehold(page);
  const list = await newList(home, unique("Payments"));
  const day31 = `${new Date().getFullYear() + 1}-01-31`;
  await list.add("Rent", { dueDate: day31 });
  const repeats = async () => Object.fromEntries((await list.open() as unknown as { items: { name: string; repeat: string | null }[] })
    .items.map((item) => [item.name, item.repeat]));
  await page.goto(`/lists/${list.listId}`);
  await row(page, "Rent").locator(".li-row__name").click();
  const inspector = page.locator(".li-inspector");
  const question = inspector.getByRole("group", { name: /Day 31 does not come every time/ });
  await expect(question).toHaveCount(0);

  await inspector.locator("#li-repeat").selectOption("Monthly");
  await inspector.locator("#li-note").focus();
  await expect(question).toBeVisible();
  expect(await repeats()).toEqual({ Rent: null });
  await question.getByLabel("On the last day of the month").check();
  await expect.poll(repeats).toEqual({ Rent: "Monthly:last" });
  await question.getByLabel(/^Only on day 31/).check();
  await expect.poll(repeats).toEqual({ Rent: "Monthly:skip" });

  await page.reload();
  await row(page, "Rent").locator(".li-row__name").click();
  await expect(question.getByLabel(/^Only on day 31/)).toBeChecked();
  await inspector.locator("#li-due").fill(day31.replace("-31", "-10"));
  await inspector.locator("#li-note").focus();
  await expect(question).toHaveCount(0);
  await expect.poll(repeats).toEqual({ Rent: "Monthly" });
});

for (const [device, prefix] of [["desktop", "qa"], ["phone", "m-qa"]] as const) {
  test(`on a ${device} a new item that repeats on day 31 waits for the answer`, async ({ page }) => {
    if (device === "phone") await page.setViewportSize(PHONE);
    const list = await newList(await openHousehold(page), unique("Payments"));
    const items = async () => (await list.open()).items as { name: string; repeat: string | null }[];
    await page.goto(`/lists/${list.listId}`);
    if (device === "phone") await page.getByRole("button", { name: "Add item" }).click();
    const name = page.getByRole("textbox", { name: "Add item" }).last();
    await name.fill("Rent");
    const field = async (label: string) => page.locator(".lists-quick-add__action-btn").and(page.getByRole("button", { name: label })).click();
    await field("Due date");
    await page.locator(`#${prefix}-due`).fill(`${new Date().getFullYear() + 1}-01-31`);
    await field("Repeat");
    await page.locator(`#${prefix}-repeat`).selectOption("Monthly");

    await name.press("Enter");
    await expect(page.getByText("Say first when the item should appear in the short months.")).toBeVisible();
    await expect(name).toHaveValue("Rent");
    expect(await items()).toEqual([]);

    await page.getByRole("group", { name: /Day 31 does not come every time/ }).getByLabel("On the last day of the month").check();
    await name.press("Enter");
    await expect.poll(items).toMatchObject([{ name: "Rent", repeat: "Monthly:last" }]);
  });
}
