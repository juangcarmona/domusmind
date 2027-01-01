import { expect, test } from "@playwright/test";

for (const childView of [false, true]) {
  test(childView ? "a child sees the privacy exception in Agenda" : "changing Agenda scope closes the private item", async ({ page }) => {
    const familyId = "11111111-1111-4111-8111-111111111111";
    const adult = "22222222-2222-4222-8222-222222222222";
    const child = "33333333-3333-4333-8333-333333333333";
    const date = "2030-01-02";
    const members = [
      { memberId: adult, name: "Mira", isCurrentUser: !childView, isManager: true, role: "Adult" },
      { memberId: child, name: "Ivo", isCurrentUser: childView, isManager: false, role: "Child" },
    ];
    const empty = { date, events: [], tasks: [], routines: [], listItems: [] };
    const item = { itemId: "kite", listId: "picnic", title: "Kite", listName: "Picnic", note: "Secret note", dueDate: date };
    await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
    await page.route(url => url.pathname.startsWith("/api/"), async route => {
      const url = new URL(route.request().url());
      const cell = url.searchParams.get("personalMemberId") === child ? { ...empty, listItems: [item] } : empty;
      const responses: Record<string, unknown> = {
        "/api/session/mode": { mode: "local-jwt" },
        "/api/setup/status": { isInitialized: true },
        "/api/auth/me": { userId: childView ? child : adult, email: "member@example.test" },
        "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
        [`/api/families/${familyId}/members`]: members,
        [`/api/families/${familyId}/weekly-grid`]: { weekStart: "2029-12-31", weekEnd: "2030-01-06",
          members: [{ ...members[1], cells: [cell] }], sharedCells: [empty] },
        [`/api/shared-lists/family/${familyId}`]: { lists: [] },
      };
      const response = responses[url.pathname] ?? (url.pathname.includes("connections") ? []
        : url.pathname.includes("/agenda/") ? { slots: [] } : undefined);
      await route.fulfill(response === undefined ? { status: 404 } : { json: response });
    });
    await page.goto(`/agenda/members/${child}?date=${date}`);
    await page.getByText("Kite", { exact: true }).click();
    await expect(page.getByText("Secret note")).toBeVisible();
    if (childView) {
      await expect(page.getByText(/can’t read lists you made private as an adult/)).toBeVisible();
    } else {
      await page.getByRole("button", { name: "Synthetic household", exact: true }).click();
      await expect(page).toHaveURL(/\/agenda\?date=2030-01-02/);
      await expect(page.getByText("Secret note")).toHaveCount(0);
      await expect(page.getByText("Kite", { exact: true })).toHaveCount(0);
    }
  });
}
