import { expect, test, type Page } from "@playwright/test";

for (const width of [393, 1440]) {
  test(`opens a confirmed personal agent from Chats at ${width}px`, async ({ page }) => {
    await checkPersonalPicker(page, width);
  });
}

async function checkPersonalPicker(page: Page, width: number) {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let drafts: object[] = [];
  let active = false;
  let portrait = "elephant";
  let paused = false;
  let manager = false;
  let turns: object[] = [];
  const privateRoute = `/api/agents/personal/${userId}`;
  await page.setViewportSize({ width, height: 852 });
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "personal-draft-browser-fixture"));
  const replies: Record<string, unknown> = {
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [{ memberId: userId, familyId, name: "Member", isCurrentUser: true, isManager: false, role: "Child" }],
    "/api/agents": ["owl", "elephant", "squirrel"].map(id => ({ id, tools: [], delegates: [] })),
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/agents/personal/chat-options") {
      await route.fulfill({ json: active && !paused && !manager ? [{ id: userId, name: "Sketchbook" }] : [] });
      return;
    }
    if (manager && path === `/api/families/${familyId}/members`) {
      await route.fulfill({ json: [{ memberId: familyId, familyId, name: "Manager", isCurrentUser: true, isManager: true, role: "Adult" }] });
      return;
    }
    if (path === "/api/agents/personal-drafts" && route.request().method() === "POST") {
      const input = route.request().postDataJSON();
      expect(input).toEqual({ name: "Sketchbook", purpose: "Help me plan drawing practice", acknowledgedChildDisclosure: true, portrait: "elephant", agentType: "elephant" });
      const draft = { id: userId, revision: familyId, canEdit: true, name: input.name, purpose: input.purpose, portrait, agentType: input.agentType };
      drafts = [draft];
      await route.fulfill({ status: 201, json: draft });
      return;
    }
    if (path === `/api/agents/personal-drafts/${userId}` && route.request().method() === "PUT") {
      const input = route.request().postDataJSON();
      expect(input).toMatchObject({ portrait: "squirrel", revision: familyId, acknowledgedChildDisclosure: true });
      portrait = input.portrait;
      const updated = { id: userId, revision: familyId, canEdit: true, name: input.name, purpose: input.purpose, portrait, agentType: input.agentType };
      drafts = [updated];
      await route.fulfill({ json: updated });
      return;
    }
    if (path === `${privateRoute}/confirmation`) {
      expect(route.request().postDataJSON()).toEqual({ revision: familyId, acknowledgedScope: true });
      active = true;
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === `${privateRoute}/chat` && route.request().method() === "POST") {
      const input = route.request().postDataJSON();
      expect(input).toMatchObject({ text: "What should I draw today?", revision: familyId });
      expect(input.requestId).toBeTruthy();
      turns = [{ id: userId, question: input.text, status: "completed", answer: "Draw three leaves." }];
      await route.fulfill({ status: 202, json: { id: userId } });
      return;
    }
    if (path === `${privateRoute}/chat`) {
      await route.fulfill({ json: {
        agentId: userId, revision: familyId, name: "Sketchbook", purpose: "Help me plan drawing practice",
        state: active ? paused ? "paused" : "running" : "draft", canConfirm: !active,
        canSend: active && !paused && !manager, canSetAvailability: active, disclosedToManagers: !manager, turns, portrait,
      } });
      return;
    }
    if (path === `${privateRoute}/availability`) {
      expect(route.request().postDataJSON()).toEqual({ revision: familyId, enabled: false });
      paused = true;
      await route.fulfill({ status: 204 });
      return;
    }
    const body = path === "/api/agents/personal-drafts" ? {
      child: true, drafts, types: [{ id: "elephant", name: "Elephant", instructions: "Help with the Agenda", tools: [] }],
    } : replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto("/agents/elephant");
  await expect(page.locator(".agent-entry").filter({ hasText: "Elephant" }).locator("img")).toBeVisible();
  await expect(page.locator(".agent-detail-header img")).toHaveAttribute("src", /elephant/i);
  await page.getByRole("link", { name: /Squirrel/ }).first().click();
  await expect(page.locator(".agent-detail-header img")).toHaveAttribute("src", /squirrel/i);
  await page.getByRole("link", { name: "Personal agents" }).click();
  await expect(page.getByText("The adults who manage your household can read your new personal agent drafts.")).toBeVisible();
  await page.getByRole("button", { name: "Create draft" }).click();
  await expect(page.getByLabel("Agent name")).toBeDisabled();
  await page.getByLabel("I understand who can read my draft.").check();
  await expect(page.getByLabel("Agent type")).toHaveValue("elephant");
  await expect(page.getByLabel("Agent name")).toHaveAttribute("placeholder", "Elephant");
  await page.getByLabel("Agent name").fill("Sketchbook");
  await page.getByLabel("What do you want this agent to help you with?").fill("Help me plan drawing practice");
  await page.getByLabel("Agent icon").selectOption("elephant");
  await expect(page.locator("form .agent-portrait img")).toHaveAttribute("src", /elephant/i);
  await page.getByRole("button", { name: "Save draft" }).click();
  await expect(page.getByRole("heading", { name: "Sketchbook" })).toBeVisible();
  await expect(page.getByText("Drafts cannot access data, take actions or join chats.")).toBeVisible();
  await expect(page.locator(".personal-agent-draft img")).toHaveAttribute("src", /elephant/i);
  await page.getByRole("button", { name: "Edit", exact: true }).click();
  await page.getByLabel("I understand who can read my draft.").check();
  await expect(page.getByLabel("Agent icon")).toHaveValue("elephant");
  await page.getByLabel("Agent icon").selectOption("squirrel");
  await page.getByRole("button", { name: "Save draft" }).click();
  await expect(page.locator(".personal-agent-draft img")).toHaveAttribute("src", /squirrel/i);
  await page.reload();
  await expect(page.locator(".personal-agent-draft img")).toHaveAttribute("src", /squirrel/i);
  await page.getByRole("link", { name: "Open private chat" }).click();
  await expect(page.getByRole("heading", { name: "Sketchbook" })).toBeVisible();
  await expect(page.locator(".chats-header img")).toHaveAttribute("src", /squirrel/i);
  await expect(page.getByText("The adults who manage your household can read your questions and replies.")).toBeVisible();
  await expect(page.getByRole("textbox", { name: "Message your agent" })).toHaveCount(0);
  await page.getByRole("button", { name: "Confirm and start chatting" }).click();
  await expect(page.getByRole("textbox", { name: "Message your agent" })).toBeVisible();
  await page.getByRole("link", { name: "Chats", exact: true }).last().click();
  const selector = page.getByRole("combobox", { name: "Agent", exact: true });
  await expect(selector.getByRole("option", { name: "Sketchbook" })).toHaveCount(1);
  await selector.selectOption({ label: "Sketchbook" });
  await expect(page).toHaveURL(new RegExp(`/chats/personal/${userId}$`));
  await expect(selector).toHaveValue(`personal:${userId}`);
  await expect(page.locator(".chat-agent-select img")).toHaveAttribute("src", /squirrel/i);
  await page.getByRole("textbox", { name: "Message your agent" }).fill("What should I draw today?");
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page.getByText("Draw three leaves.")).toBeVisible();
  await expect(page.getByText("The adults who manage your household can read your questions and replies.")).toBeVisible();
  await selector.selectOption("owl");
  await expect(page).toHaveURL(/\/chats\?agent=owl$/);
  await selector.selectOption({ label: "Sketchbook" });
  await expect(page.getByText("Draw three leaves.")).toBeVisible();
  await page.getByRole("button", { name: "Pause agent" }).click();
  await expect(page.getByRole("textbox", { name: "Message your agent" })).toHaveCount(0);
  await expect(page.getByText("Draw three leaves.")).toBeVisible();
  await expect(selector.getByRole("option", { name: "Sketchbook" })).toHaveCount(0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
  paused = false;
  manager = true;
  await page.goto(`/chats/personal/${userId}`);
  await expect(page.getByText("Draw three leaves.")).toBeVisible();
  await expect(page.getByText("You can read this chat.")).toBeVisible();
  await expect(selector.getByRole("option", { name: "Sketchbook" })).toHaveCount(0);
  await expect(page.getByRole("textbox", { name: "Message your agent" })).toHaveCount(0);
}
