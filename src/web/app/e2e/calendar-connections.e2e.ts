import { expect, test, type Page } from "@playwright/test";
import { openHousehold, type HouseholdSession } from "./household-session.fixture";

// What a person sees of their Outlook connections in Settings. Only the calls about connections are simulated, because no test calls
// Microsoft. The API is checked with a simulated account in tests/backend/DomusMind.Api.Tests/Calendar/Behaviours/OutlookBehaviours.cs.
const connection = (id: string, label: string, changes: object = {}) => ({
  connectionId: id, memberId: "", provider: "microsoft", providerLabel: "Outlook", accountEmail: `${label.toLowerCase()}@example.test`,
  accountDisplayLabel: label, selectedCalendarCount: 2, forwardHorizonDays: 90, scheduledRefreshEnabled: true, scheduledRefreshIntervalMinutes: 60,
  lastSuccessfulSyncUtc: "2027-03-01T08:00:00Z", lastSyncAttemptUtc: "2027-03-01T08:00:00Z", lastSyncFailureUtc: null, status: "success",
  isSyncInProgress: false, importedEntryCount: 4, lastErrorCode: null, lastErrorMessage: null, ...changes,
});
type Connection = ReturnType<typeof connection>;

async function simulate(page: Page, home: HouseholdSession, connections: Connection[]) {
  const saved: { scheduledRefreshEnabled: boolean; forwardHorizonDays: number }[] = [];
  const base = `/api/families/${home.familyId}/members/${home.memberId}/external-calendar-connections`;
  await page.route((url) => url.pathname.startsWith(base), async (route) => {
    const [method, rest] = [route.request().method(), new URL(route.request().url()).pathname.slice(base.length)];
    const found = connections.find((item) => rest.startsWith(`/${item.connectionId}`));
    if (rest === "") return route.fulfill({ json: connections });
    if (rest === "/sync") {
      for (const item of connections) if (item.status === "success") item.lastSuccessfulSyncUtc = "2027-03-02T09:00:00Z";
      const accepted = connections.filter((item) => item.status === "success").length;
      return route.fulfill({ json: { requestedConnectionCount: connections.length, acceptedConnectionCount: accepted } });
    }
    if (method === "DELETE") {
      connections.splice(connections.indexOf(found!), 1);
      return route.fulfill({ status: 204 });
    }
    if (method === "PUT") {
      saved.push(route.request().postDataJSON());
      Object.assign(found!, { scheduledRefreshEnabled: saved.at(-1)!.scheduledRefreshEnabled, forwardHorizonDays: saved.at(-1)!.forwardHorizonDays });
    }
    if (rest.endsWith("/sync")) found!.lastSuccessfulSyncUtc = "2027-03-02T09:00:00Z";
    const calendars = [{ calendarId: "home", calendarName: "Home", isDefault: true, isSelected: true }];
    return route.fulfill({ json: { ...found, tenantId: null, feeds: [], availableCalendars: calendars } });
  });
  return saved;
}
const open = (page: Page) => page.goto("/account?tab=calendars");
const card = (page: Page, label: string) => page.locator(".calendar-connection-card").filter({ hasText: label });

test("each connection shows its account, its calendars, how far it reads and its state", async ({ page }) => {
  const home = await openHousehold(page);
  await simulate(page, home, [connection("a", "Work"), connection("b", "Personal", { status: "auth_expired", lastErrorMessage: "Connect the account again." })]);
  await open(page);

  for (const text of ["Outlook", "work@example.test", "2 calendar(s) selected", "Next 90 days", "Last sync", "Healthy"]) await expect(card(page, "Work")).toContainText(text);
  await expect(card(page, "Personal")).toContainText("Authorization expired");
  await card(page, "Personal").getByRole("button").first().click();
  await expect(card(page, "Personal")).toContainText("Connect the account again.");
});

test("a person syncs one calendar or all of them, and one that fails is not hidden", async ({ page }) => {
  const home = await openHousehold(page);
  const connections = [connection("a", "Work"), connection("b", "Personal", { status: "auth_expired" })];
  await simulate(page, home, connections);
  await open(page);
  const before = await card(page, "Work").locator(".calendar-connection-feed-count").textContent();

  await page.getByRole("button", { name: "Sync calendars" }).click();

  await expect(page.getByRole("status").filter({ hasText: "Synced: 1 of 2." })).toBeVisible();
  await expect(card(page, "Personal")).toContainText("Authorization expired");
  await expect(card(page, "Work").locator(".calendar-connection-feed-count")).not.toHaveText(before!);
  await card(page, "Work").getByRole("button").first().click();
  await card(page, "Work").getByRole("button", { name: "Sync now" }).click();
  await expect(card(page, "Work").getByRole("button", { name: "Sync now" })).toBeEnabled();
  await expect(page).toHaveURL(/\/(account|settings)/);
});

test("a person changes how far a connection reads and stops its automatic refresh", async ({ page }) => {
  const home = await openHousehold(page);
  const saved = await simulate(page, home, [connection("a", "Work")]);
  await open(page);
  await expect(page.getByRole("button", { name: "Sync calendars" })).toHaveCount(0);
  await card(page, "Work").getByRole("button").first().click();

  await card(page, "Work").getByRole("button", { name: "180 days" }).click();
  await card(page, "Work").getByLabel("Refresh automatically every 60 minutes").uncheck();
  await card(page, "Work").getByRole("button", { name: "Save selection" }).click();

  await expect(card(page, "Work")).toContainText("Next 180 days");
  expect(saved).toEqual([expect.objectContaining({ forwardHorizonDays: 180, scheduledRefreshEnabled: false })]);
});

test("disconnecting says what disappears and what stays, and does nothing until it is confirmed", async ({ page }) => {
  const home = await openHousehold(page);
  await simulate(page, home, [connection("a", "Work")]);
  await open(page);
  await card(page, "Work").getByRole("button").first().click();
  let message = "";
  page.once("dialog", (dialog) => { message = dialog.message(); void dialog.dismiss(); });
  await card(page, "Work").getByRole("button", { name: "Disconnect", exact: true }).click();
  await expect.poll(() => message).toMatch(/disappear from the Agenda\. The Plans of the household do not change/);
  await expect(card(page, "Work")).toBeVisible();

  page.once("dialog", (dialog) => void dialog.accept());
  await card(page, "Work").getByRole("button", { name: "Disconnect", exact: true }).click();

  await expect(card(page, "Work")).toHaveCount(0);
  await expect(page.getByText(/events appear in the Agenda, where they can be read and not changed/)).toBeVisible();
  await expect(page.getByRole("button", { name: "Connect Outlook" })).toBeVisible();
});

test("an imported event says where it comes from, is only read and opens in Outlook, unless it shows less detail", async ({ page }) => {
  const home = await openHousehold(page);
  const date = "2030-01-02";
  const event = (eventId: string, title: string, source: object) => ({
    eventId, title, date, time: "10:00", endDate: date, endTime: "11:00", status: "confirmed", color: "#123456", participants: [], isReadOnly: true,
    source: "external_calendar", ...source,
  });
  await page.route((url) => url.pathname.endsWith("/weekly-grid"), async (route) => {
    const grid = await (await route.fetch()).json() as { members: { memberId: string; cells: { date: string; events: unknown[] }[] }[] };
    grid.members.find((member) => member.memberId === home.memberId)!.cells.find((cell) => cell.date.startsWith(date))?.events.push(
      event("11111111-1111-4111-8111-111111111111", "Stand-up", { providerLabel: "Outlook", openInProviderUrl: "https://outlook.example.test/stand-up" }),
      event("22222222-2222-4222-8222-222222222222", "Busy", {}));
    await route.fulfill({ json: grid });
  });
  await page.goto(`/agenda?date=${date}`);
  const entry = (title: string) => page.locator(".wg-item").filter({ hasText: title });
  await expect(entry("Stand-up").locator(".wg-item-readonly-cue")).toHaveText("Outlook");

  await entry("Stand-up").click();
  const detail = page.locator(".agenda-inspector-item");
  await expect(detail.getByRole("link")).toHaveAttribute("href", "https://outlook.example.test/stand-up");
  await expect(page.locator("#plan-form-title")).toHaveCount(0);
  await entry("Busy").click();
  await expect(detail).toContainText("10:00");
  await expect(detail.getByRole("link")).toHaveCount(0);
});

test("the Agenda of a person says when their Outlook has to be connected again, and only then", async ({ page }) => {
  const home = await openHousehold(page);
  const connections = [connection("a", "Work")];
  await simulate(page, home, connections);
  const notice = page.getByText("Outlook needs you to connect again");
  const loaded = () => page.waitForResponse((response) => response.url().endsWith("/external-calendar-connections"));
  let answer = loaded();
  await page.goto(`/agenda/members/${home.memberId}`);
  await answer;
  await expect(notice).toHaveCount(0);

  connections[0].status = "auth_expired";
  answer = loaded();
  await page.reload();
  await answer;
  await expect(notice).toBeVisible();
  await page.getByRole("link", { name: "Connect again" }).click();

  await expect(card(page, "Work")).toContainText("Authorization expired");
});
