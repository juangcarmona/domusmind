import { randomUUID } from "node:crypto";
import { expect, test, type Page } from "@playwright/test";
import { openHousehold } from "./household-session.fixture";

// The shell that every surface shares, and Settings. Each surface has its own file.
const PHONE = { width: 390, height: 844 };
const SURFACES = [["Agenda", /\/agenda/], ["Chats", /\/chats/], ["Lists", /\/lists/], ["Meals", /\/meal-planning/], ["Areas", /\/areas/], ["Homes", /\/homes/], ["Inventory", /\/assets/]] as const;
const rail = (page: Page) => page.getByRole("complementary", { name: "Primary navigation" });
const current = (page: Page) => rail(page).getByRole("navigation").locator("[aria-current=page]");

test("a person moves between the surfaces inside the same shell, which marks where they are", async ({ page }) => {
  const home = await openHousehold(page);
  await page.goto("/");
  await expect(page).toHaveURL(/\/agenda/);
  const frame = await rail(page).boundingBox();

  for (const [name, address] of SURFACES) {
    await rail(page).getByRole("link", { name, exact: true }).click();
    await expect(page).toHaveURL(address);
    await expect(current(page)).toHaveText(name);
    expect(await rail(page).boundingBox()).toEqual(frame);
    await expect(page.locator("main.app-main")).not.toBeEmpty();
  }

  await page.goto(`/agenda/members/${home.memberId}`);
  await expect(current(page)).toHaveText("Agenda");
});

test("on a phone the navigation opens over the surface and leaves it the whole screen", async ({ page }) => {
  await page.setViewportSize(PHONE);
  await openHousehold(page);
  await page.goto("/agenda");
  await expect(rail(page)).toBeHidden();
  expect((await page.locator("main.app-main").boundingBox())!.width).toBe(PHONE.width);

  for (const [name, address] of SURFACES) {
    await page.getByRole("button", { name: "Open navigation" }).click();
    const drawer = page.getByRole("navigation", { name: "Mobile navigation" });
    await drawer.getByRole("link", { name, exact: true }).click();
    await expect(page).toHaveURL(address);
    await expect(drawer).toHaveCount(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth), `${name} fits`).toBeLessThanOrEqual(0);
  }
});

test("a person adds things and reads them without leaving where they are", async ({ page }) => {
  const home = await openHousehold(page);
  const [area, plan, item] = ["Garden", "Buy plants", "Soil"].map((name) => `${name} ${randomUUID().slice(0, 8)}`);
  await home.send("POST", "/api/responsibility-domains", { familyId: home.familyId, name: area, color: "#2F855A" });
  const { listId } = await home.send<{ listId: string }>("POST", "/api/shared-lists", { familyId: home.familyId, name: `Garden ${randomUUID().slice(0, 8)}` });

  await page.goto("/areas");
  await page.getByText(area).first().click();
  await page.locator(".inspector-panel").getByRole("button", { name: "+ Plan" }).click();
  await page.locator("#plan-form-title").fill(plan);
  await page.locator("#plan-form-start-date").fill("2030-03-12");
  await page.getByRole("button", { name: "Schedule", exact: true }).click();
  await expect(page.locator("#plan-form-title")).toHaveCount(0);
  await expect(page).toHaveURL(/\/areas/);

  await page.goto(`/lists/${listId}`);
  const add = page.locator(".lists-quick-add input[type=text]").filter({ visible: true }).first();
  await add.fill(item);
  await add.press("Enter");
  await expect(page.locator(".li-row").filter({ hasText: item })).toBeVisible();
  await expect(page).toHaveURL(new RegExp(`/lists/${listId}`));
});

test("the menu shows its groups in order, and a section marks the surface that holds it", async ({ page }) => {
  await openHousehold(page);
  await page.goto("/agenda");
  const names = SURFACES.map(([name]) => name);
  await expect(rail(page).getByRole("navigation").getByRole("link")).toHaveText([...names, ...await rail(page).getByRole("link", { name: "Documents", exact: true }).count() ? ["Documents"] : []]);
  await expect(rail(page).getByRole("list", { name: "Family" }).getByRole("link")).toHaveText(["Lists", "Meals", "Areas"]);

  await rail(page).getByRole("link", { name: "Chats", exact: true }).click();
  await page.getByRole("navigation", { name: "Chats" }).getByRole("link", { name: "Agents" }).click();
  await expect(page).toHaveURL(/\/agents/);
  await expect(current(page)).toHaveText("Chats");
});

test("an address from before a surface moved opens it in its new place", async ({ page }) => {
  await openHousehold(page);
  await page.goto("/recipes");
  await expect(page.getByRole("navigation", { name: "Meals" }).getByRole("link", { name: "Recipes" })).toHaveAttribute("aria-current", "page");
  await expect(current(page)).toHaveText("Meals");

  await page.goto("/settings?tab=people");
  await expect(page).toHaveURL(/\/family-settings\?tab=people$/);
  await expect(page.getByRole("button", { name: "Add member" })).toBeVisible();
  await page.goto("/settings");
  await expect(page).toHaveURL(/\/account$/);
});

test("My account opens on the profile of the person, which they can edit, with their calendars one step away", async ({ page }) => {
  const home = await openHousehold(page);
  const me = (await home.send<{ memberId: string; name: string }[]>("GET", `/api/families/${home.familyId}/members`)).find((person) => person.memberId === home.memberId)!;
  await page.goto("/agenda");
  await page.getByRole("button", { name: "Open account menu" }).click();
  await page.getByRole("menuitem", { name: "My account" }).click();

  await expect(page.getByRole("tab")).toHaveText(["Profile", "Calendars", "Gmail", "Access"]);
  await expect(page.getByRole("tab", { name: "Profile" })).toHaveAttribute("aria-selected", "true");
  const panel = page.getByRole("tabpanel");
  await expect(panel).toContainText(me.name);
  await expect(panel.getByRole("button", { name: "Edit profile" })).toBeVisible();
  await expect(rail(page)).toBeVisible();
  await page.getByRole("tab", { name: "Calendars" }).click();
  await expect(panel.getByRole("button", { name: "Connect Outlook" })).toBeInViewport();
});

test("Family settings holds what affects everyone, and only the operator finds Administration", async ({ page }) => {
  await openHousehold(page);
  await page.goto("/agenda");
  const asked = page.waitForResponse((response) => response.url().includes("/api/operation/homes"));
  await page.getByRole("button", { name: "Open account menu" }).click();
  expect((await asked).status()).toBe(403);
  for (const name of ["My account", "Family settings", "About"]) await expect(page.getByRole("menuitem", { name, exact: true })).toBeVisible();
  await expect(page.getByRole("menuitem", { name: "Administration" })).toHaveCount(0);
  await page.getByRole("menuitem", { name: "Family settings" }).click();
  await expect(page.getByRole("tab")).toHaveText(["Household", "People", "Telegram", "Storage", "AI models"]);
  await expect(page.getByRole("tabpanel").getByLabel("Household name")).toBeVisible();

  await page.goto("/administration");
  await expect(page).toHaveURL(/\/agenda/);
});

test("Gmail connects a second mailbox through consent and disconnects it independently", async ({ page }) => {
  await openHousehold(page);
  const primary = { connectionId: randomUUID(), address: "primary@example.test" };
  const secondary = { connectionId: randomUUID(), address: "secondary@example.test" };
  const callback = "/settings/oauth/gmail/callback";
  let mailboxes = [primary];
  let completions = 0;
  await page.route("**/api/personal/gmail/connections**", async route => {
    const request = route.request();
    const url = new URL(request.url());
    if (url.pathname.endsWith("/auth-url")) {
      expect(url.searchParams.get("redirectUri")).toBe(url.origin + callback);
      await route.fulfill({ json: { authorizationUrl: url.origin + callback + "?code=fixture-code&state=fixture-state" } });
    } else if (request.method() === "POST") {
      expect(request.postDataJSON()).toEqual({
        authorizationCode: "fixture-code", state: "fixture-state", redirectUri: url.origin + callback,
      });
      completions++;
      mailboxes = [...mailboxes, secondary];
      await route.fulfill({ json: secondary });
    } else if (request.method() === "DELETE") {
      expect(url.pathname.endsWith("/" + secondary.connectionId)).toBe(true);
      mailboxes = [primary];
      await route.fulfill({ status: 204 });
    } else {
      await route.fulfill({ json: mailboxes });
    }
  });

  await page.goto("/account?tab=gmail");
  await expect(page.getByText(primary.address, { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Connect an account" }).click();
  await expect(page.getByText(secondary.address, { exact: true })).toBeVisible();
  await expect(page).toHaveURL(new RegExp(callback + "$"));
  expect(completions).toBe(1);

  page.once("dialog", dialog => dialog.accept());
  await page.getByText(secondary.address, { exact: true }).locator("..").getByRole("button", { name: "Disconnect" }).click();
  await expect(page.getByText(secondary.address, { exact: true })).toHaveCount(0);
  await expect(page.getByText("To remove the permission from Google", { exact: false })).toBeVisible();
  await expect(page.getByRole("link", { name: "Manage access in your Google Account" }))
    .toHaveAttribute("href", "https://myaccount.google.com/connections");
  await expect(page.getByText(primary.address, { exact: true })).toBeVisible();
});

test("a private Mail chat opens Gmail sources and keeps other URLs inert", async ({ page }) => {
  await openHousehold(page);
  const agentId = randomUUID();
  const url = "https://mail.google.com/mail/u/0/#all/insurance";
  await page.route(`**/api/agents/personal/${agentId}/chat`, route => route.fulfill({
    json: {
      agentId, revision: randomUUID(), name: "Mail test", purpose: "Review Gmail", tools: ["search_gmail"],
      state: "running", canConfirm: false, canSend: true, canSetAvailability: true, disclosedToManagers: false,
      turns: [{
        id: randomUUID(), question: "Did Gema reply?", status: "completed",
        answer: `She replied. [Open the Gmail thread](${url}). [Other source](https://elsewhere.example.test/).`,
      }],
    },
  }));

  await page.goto(`/chats/personal/${agentId}`);
  const answer = page.getByRole("log");
  const source = answer.getByRole("link", { name: "Open the Gmail thread" });
  await expect(source).toHaveAttribute("href", url);
  await expect(source).toHaveAttribute("rel", "noopener noreferrer");
  await expect(answer.getByText("Other source")).toBeVisible();
  await expect(answer.getByRole("link", { name: "Other source" })).toHaveCount(0);
});
