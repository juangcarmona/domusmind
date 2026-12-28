import { expect, test } from "@playwright/test";

test("calendar owner chooses a shared label without changing the provider calendar", async ({ page }) => {
  test.setTimeout(30000);
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const connectionId = "33333333-3333-4333-8333-333333333333";
  const feedId = "44444444-4444-4444-8444-444444444444";
  const base = `/api/families/${familyId}/members/${userId}/external-calendar-connections`;
  let sharingLabel: string | null = null;
  let writes = 0;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === `${base}/${connectionId}/feeds/${feedId}/sharing` && route.request().method() === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ mode: "label", label: "Work" });
      sharingLabel = "Work";
      writes++;
      await route.fulfill({ status: 204 });
      return;
    }
    const connection = {
      connectionId, memberId: userId, provider: "microsoft", providerLabel: "Outlook", accountEmail: "owner@example.test",
      accountDisplayLabel: null, selectedCalendarCount: 1, forwardHorizonDays: 90, scheduledRefreshEnabled: true,
      scheduledRefreshIntervalMinutes: 60, lastSuccessfulSyncUtc: null, lastSyncAttemptUtc: null,
      lastSyncFailureUtc: null, status: "connected", isSyncInProgress: false, importedEntryCount: 1,
      lastErrorCode: null, lastErrorMessage: null,
    };
    const detail = {
      ...connection, tenantId: null,
      feeds: [{ feedId, calendarId: "work-calendar", calendarName: "Work calendar", isSelected: true,
        lastSuccessfulSyncUtc: null, windowStartUtc: null, windowEndUtc: null, defaultSharingLabel: sharingLabel }],
      availableCalendars: [{ calendarId: "work-calendar", calendarName: "Work calendar", isSelected: true, isDefault: true }],
    };
    const responses: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "owner@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [{ memberId: userId, name: "Owner", isCurrentUser: true, isManager: true }],
      [base]: [connection],
      [`${base}/${connectionId}`]: detail,
      [`/api/families/${familyId}/calendar-subscriptions`]: [],
    };
    const response = responses[path];
    await route.fulfill(response === undefined ? { status: 404 } : { json: response });
  });

  await page.goto("/settings?tab=connectedCalendars");
  await page.getByRole("button", { name: /owner@example\.test connected/ }).click();
  await page.getByLabel("Family visibility").selectOption("label");
  await page.getByLabel("Label, for example Work").fill("Work");
  await page.getByRole("button", { name: "Save visibility" }).click();
  await expect.poll(() => writes).toBe(1);
  await expect(page.getByLabel("Label, for example Work")).toHaveValue("Work");
  await page.getByRole("button", { name: "Connect Outlook", exact: true }).click();
  await expect(page.getByText(/Eligible events are shared with your household by default/)).toBeVisible();
});

test("calendar owner overrides one event without changing the calendar default", async ({ page }) => {
  test.setTimeout(30000);
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const connectionId = "33333333-3333-4333-8333-333333333333";
  const entryId = "55555555-5555-4555-8555-555555555555";
  const date = "2030-01-02";
  const sharingPath = `/api/families/${familyId}/members/${userId}/external-calendar-entries/${entryId}/sharing`;
  let label: string | null = null;
  let writes = 0;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === `/api/families/${familyId}/members/${userId}/external-calendar-connections/${connectionId}/entries/${entryId}/sharing` && route.request().method() === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ mode: "label", label: "Work" });
      label = "Work";
      writes++;
      await route.fulfill({ status: 204 });
      return;
    }
    const event = { eventId: entryId, title: label ?? "Private meeting title", date, time: "10:00", endDate: date,
      endTime: "11:00", status: "confirmed", color: "#123456", participants: [], isReadOnly: true, source: "external_calendar" };
    const cell = { date, events: [event], tasks: [], routines: [], listItems: [] };
    const responses: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "owner@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [{ memberId: userId, name: "Owner", isCurrentUser: true, isManager: true }],
      [`/api/families/${familyId}/weekly-grid`]: { weekStart: "2029-12-31", weekEnd: "2030-01-06", members: [{ memberId: userId, name: "Owner", role: "Adult", cells: [cell] }], sharedCells: [] },
      [sharingPath]: { connectionId, mode: label ? "label" : "inherit", label },
    };
    const response = responses[path];
    await route.fulfill(response === undefined ? { status: 404 } : { json: response });
  });

  await page.goto(`/agenda/members/${userId}?date=${date}&mode=day`);
  await page.getByText("Private meeting title", { exact: true }).click();
  await expect(page.getByText(/its individual choice may be lost/)).toBeVisible();
  await page.getByLabel("Family visibility").selectOption("label");
  await page.getByLabel("Label, for example Work").fill("Work");
  await page.getByRole("button", { name: "Save visibility" }).click();
  await expect.poll(() => writes).toBe(1);
  await expect(page.getByText("Work", { exact: true })).toBeVisible();
});
