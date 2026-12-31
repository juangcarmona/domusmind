import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

test("Agents, automations and private requests are reachable on desktop and mobile", async ({ page }, testInfo) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  const threadId = "33333333-3333-4333-8333-333333333333";
  const noticeId = "44444444-4444-4444-8444-444444444444";
  const createdAtUtc = "2026-12-22T09:00:00Z";
  const conversationId = "aaaaaaa1-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
  const responses = {
    request: {
      id: "request", agent: "owl", documentsConsulted: true, status: "completed", outcomeCode: null,
      answer: "A synthetic agenda answer", answeredBy: { endpoint: "fixture-model", kind: "Local" },
      contributions: [{ agent: "beaver", part: "Find the warranty", status: "completed" }],
    },
    direct: {
      id: "direct", agent: "beaver", documentsConsulted: true, status: "completed", outcomeCode: null,
      answer: "Synthetic answer from Beaver", answeredBy: null, contributions: [],
    },
  };
  const turns: { text: string; createdAt: string; request: (typeof responses)[keyof typeof responses] }[] = [];
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  let noticeLoads = 0;
  let retried = false;
  let confirmed = false;
  let automationState = "enabled";
  let newSchedule = false;
  let previewed = false;
  let sourceGranted = false;
  let published = false;
  const replies: Record<string, unknown> = {
    "/api/operation/homes": [],
    "/api/agents": [
      { id: "owl", tools: ["ask_specialist"], delegates: ["beaver"] },
      { id: "beaver", tools: ["search_knowledge"], delegates: [] },
      { id: "elephant", tools: ["read_agenda"], delegates: [] },
      { id: "squirrel", tools: ["read_shopping"], delegates: [] },
    ],
    "/api/session/mode": { mode: "local-jwt" },
    "/api/setup/status": { isInitialized: true },
    "/api/auth/me": { userId, email: "fixture@example.test" },
    "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
    [`/api/families/${familyId}/members`]: [
      { memberId: userId, familyId, name: "Synthetic member", isCurrentUser: true, role: "Adult" },
    ],
    "/api/chats": [
      { chatThreadId: threadId, title: "Retained thread", kind: "Household" },
      { chatThreadId: noticeId, title: "Notices", kind: "Notices" },
    ],
    [`/api/chats/${noticeId}/messages`]: [{ chatMessageId: "message", authorName: "Synthetic agent",
      authorType: "Assistant", text: "Private scheduled result", createdAtUtc }],
  };
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === "/api/agent-requests" && route.request().method() === "POST") {
      const body = route.request().postDataJSON();
      const direct = body.agent === "beaver";
      expect(body).toEqual(direct ? { text: "Find the warranty", agent: "beaver", conversationId }
        : { text: "What is on the agenda?", agent: "owl" });
      expect(route.request().headers()["idempotency-key"]).toBeTruthy();
      const id = direct ? "direct" : "request";
      turns.push({ text: body.text, request: responses[id], createdAt: createdAtUtc });
      await route.fulfill({ status: 202, json: { id, status: "queued", conversationId } });
      return;
    }
    if (path === "/api/agent-conversations") {
      await route.fulfill({ json: turns.length ? [
        { id: conversationId, title: turns[0].text, updatedAt: createdAtUtc },
        ...Array.from({ length: 30 }, (_, index) => ({
          id: `older-${index}`, title: `Earlier conversation ${index + 1}`, updatedAt: createdAtUtc,
        })),
      ] : [] });
      return;
    }
    if (path === `/api/agent-conversations/${conversationId}`) {
      await route.fulfill({ json: { id: conversationId, turns, hasOlder: false } });
      return;
    }
    if (path === "/api/agent-requests/request" || path === "/api/agent-requests/direct") {
      await route.fulfill({ json: responses[path.endsWith("direct") ? "direct" : "request"] });
      return;
    }
    if (path === "/api/home/action-offers/") {
      await route.fulfill({ json: confirmed ? [] : [{
        code: "0123456789abcdef", description: "Turn off the study light", expiresAt: "2030-01-01T10:00:00Z",
      }] });
      return;
    }
    if (path === "/api/home/action-offers/0123456789abcdef/confirm") {
      expect(route.request().method()).toBe("POST");
      expect(confirmed).toBe(false);
      confirmed = true;
      await route.fulfill({ json: { status: "ResultUnknown", reportedValue: null, reportedAt: null } });
      return;
    }
    if (path === "/api/platform/triggers/preview") {
      expect(route.request().postDataJSON()).toEqual({ atLocal: "08:15", timeZoneId: "Europe/Madrid", count: 3 });
      previewed = true;
      await route.fulfill({ json: { occurrences: [{ localDate: "2026-12-29", dueAt: "2026-12-29T07:15:00Z", skipped: null }] } });
      return;
    }
    const originalTrigger = { id: "summary", job: "source-change-summary", state: automationState, atLocal: "07:00", timeZoneId: "Europe/Madrid", owner: userId,
      grants: { source: true, execution: true, publication: true } };
    const createdTrigger = { ...originalTrigger, id: "new-summary", state: "disabled", atLocal: "08:15",
      grants: { source: sourceGranted, execution: false, publication: false } };
    if (path === "/api/platform/triggers/") {
      if (route.request().method() === "POST") {
        expect(route.request().postDataJSON()).toEqual({ atLocal: "08:15", timeZoneId: "Europe/Madrid", job: "source-change-summary",
          sourceModule: "agenda", sourceRecordId: familyId });
        expect(previewed).toBe(true);
        newSchedule = true;
        await route.fulfill({ status: 201, json: createdTrigger });
      } else {
        await route.fulfill({ json: newSchedule ? [originalTrigger, createdTrigger] : [originalTrigger] });
      }
      return;
    }
    if (path === "/api/platform/triggers/new-summary/grants") {
      expect(route.request().postDataJSON()).toEqual({ source: true });
      sourceGranted = true;
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === "/api/platform/triggers/new-summary") {
      expect(route.request().method()).toBe("DELETE");
      newSchedule = false;
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === "/api/platform/triggers/new-summary/occurrences") {
      await route.fulfill({ json: [] });
      return;
    }
    if (path === "/api/platform/triggers/summary/pause") {
      expect(route.request().method()).toBe("POST");
      automationState = "paused";
      await route.fulfill({ status: 204 });
      return;
    }
    if (path === "/api/platform/triggers/summary/occurrences") {
      const original = { id: "missed", dueAt: createdAtUtc, owner: userId, status: "did_not_run", cause: "start_window_passed" };
      const ready = { id: "ready", dueAt: createdAtUtc, owner: userId, status: "completed", result: "summarised",
        draft: "A private draft for the creator.", delivery: published ? "delivered" : "none" };
      await route.fulfill({ json: retried ? [original, { id: "retry", dueAt: createdAtUtc, retryOf: "missed", status: "pending" }, ready] : [original, ready] });
      return;
    }
    if (path === "/api/platform/triggers/occurrences/ready/publish") {
      expect(route.request().method()).toBe("POST");
      expect(published).toBe(false);
      published = true;
      await route.fulfill({ json: { delivery: "delivered" } });
      return;
    }
    if (path === "/api/platform/triggers/occurrences/missed/retry") {
      expect(route.request().method()).toBe("POST");
      retried = true;
      await route.fulfill({ status: 202, json: { occurrenceId: "retry" } });
      return;
    }
    expect(route.request().method()).toBe("GET");
    if (path === "/api/chats") noticeLoads++;
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.goto("/inbox");
  await expect(page).toHaveURL(/\/agenda(?:\?.*)?$/);
  await expect(page.getByRole("heading", { name: "Notes archive" })).toHaveCount(0);
  const desktop = page.getByRole("complementary", { name: "Primary navigation" });
  await expect(desktop.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(desktop.locator('a[href="/inbox"]')).toHaveCount(0);
  await desktop.getByRole("link", { name: "Chats", exact: true }).click();
  await page.getByRole("textbox", { name: "Your question" }).fill("What is on the agenda?");
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page.getByText("A synthetic agenda answer")).toBeVisible();
  await expect(page.getByText("fixture-model")).toBeVisible();
  await page.getByText("Agent activity", { exact: true }).click();
  await expect(page.getByText("Delegated to Beaver")).toBeVisible();
  await expect(page.getByText("Searched authorized documents and retrieved passages")).toBeVisible();
  const history = page.getByRole("navigation", { name: "History" });
  const conversation = page.locator(".chat-conversation-pane");
  const composer = page.locator(".chats-agent-request .chats-compose");
  for (const width of [1440, 2439]) {
    await page.setViewportSize({ width, height: 960 });
    const current = history.getByRole("button", { name: "What is on the agenda?" });
    await expect(current).toBeVisible();
    await expect(current).toHaveAttribute("aria-current", "page");
    await expect(history.getByRole("button", { name: "New chat" })).toBeVisible();
    await expect(page.getByText("Delegated to Beaver")).toBeInViewport();
    await expect(page.getByRole("button", { name: "Send", exact: true })).toBeInViewport();
    await expect(composer).toHaveCSS("border-top-left-radius", "0px");
    const recipient = composer.getByRole("combobox", { name: "Agent", exact: true });
    const [currentPortrait, recipientControl] = await Promise.all([
      composer.locator(".chat-agent-select .agent-portrait").boundingBox(), recipient.boundingBox(),
    ]);
    expect(recipientControl!.x - (currentPortrait!.x + currentPortrait!.width)).toBeLessThanOrEqual(12);
    const send = page.getByRole("button", { name: "Send", exact: true });
    const notices = page.getByRole("button", { name: "Notices", exact: true });
    for (const control of [send, notices]) {
      await expect(control).toHaveCSS("border-top-left-radius", "2px");
      const size = await control.boundingBox();
      expect(size!.height).toBeGreaterThanOrEqual(32);
      expect(size!.height).toBeLessThanOrEqual(40);
    }
    const [rail, pane, entry, main, panel] = await Promise.all([
      history.boundingBox(), conversation.boundingBox(), composer.boundingBox(),
      page.locator("main").boundingBox(), page.locator(".chats-agent-request").boundingBox(),
    ]);
    expect(await history.locator(".chat-history-menu").evaluate(menu => menu.scrollHeight > menu.clientHeight)).toBe(true);
    expect(rail!.width).toBeGreaterThanOrEqual(224);
    expect(rail!.x + rail!.width).toBeLessThanOrEqual(pane!.x + 1);
    expect(Math.abs(panel!.x - main!.x)).toBeLessThanOrEqual(1);
    expect(Math.abs(panel!.width - main!.width)).toBeLessThanOrEqual(1);
    expect(Math.abs(entry!.x - pane!.x)).toBeLessThanOrEqual(1);
    expect(Math.abs(entry!.width - pane!.width)).toBeLessThanOrEqual(1);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    await testInfo.attach(`private-chats-${width}.png`, { body: await page.screenshot(), contentType: "image/png" });
    if (width === 1440) {
      const originalTheme = await page.locator("html").getAttribute("data-theme");
      for (const theme of ["light", "dark"]) {
        await page.locator("html").evaluate((root, mode) => root.setAttribute("data-theme", mode), theme);
        const desktopAxe = await new AxeBuilder({ page }).include(".chats-agent-request")
          .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]).analyze();
        expect(desktopAxe.violations, theme).toEqual([]);
      }
      await page.locator("html").evaluate((root, theme) => {
        if (theme) root.setAttribute("data-theme", theme);
        else root.removeAttribute("data-theme");
      }, originalTheme);
    }
  }
  await page.setViewportSize({ width: 1440, height: 960 });

  await expect(page.getByText("Turn off the study light")).toBeVisible();
  expect(confirmed).toBe(false);
  await page.getByRole("button", { name: "Review confirmation" }).click();
  expect(confirmed).toBe(false);
  await page.getByRole("button", { name: "Confirm action" }).click();
  await expect(page.getByText("Sent once. The result is unknown.")).toBeVisible();
  await expect(page.getByRole("button", { name: "Confirm action" })).toHaveCount(0);

  await page.getByRole("navigation", { name: "Chats" }).getByRole("link", { name: "Agents", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Owl", exact: true })).toBeVisible();
  await page.getByRole("navigation", { name: "Household agents" }).getByRole("link", { name: /Beaver/ }).click();
  await expect(page).toHaveURL(/\/agents\/beaver$/);
  await expect(page.getByText("Search permitted documents")).toBeVisible();
  await page.getByRole("navigation", { name: "Household agents" }).getByRole("link", { name: /Squirrel/ }).click();
  await expect(page.getByRole("heading", { name: "Squirrel", exact: true })).toBeVisible();
  await expect(page.getByText("Read shared shopping lists", { exact: true })).toBeVisible();

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/chats");
  const prompt = page.getByRole("textbox", { name: "Your question" });
  await expect(prompt).toBeVisible();
  await expect(composer).toHaveCSS("border-top-left-radius", "0px");
  const mobileSend = page.getByRole("button", { name: "Send", exact: true });
  await expect(mobileSend).toHaveCSS("border-top-left-radius", "2px");
  expect((await mobileSend.boundingBox())!.height).toBe(44);
  await expect(page.getByRole("heading", { name: "Notices" })).toBeHidden();
  expect(noticeLoads).toBe(0);
  await prompt.focus();
  await page.setViewportSize({ width: 320, height: 500 });
  await expect(page.getByRole("button", { name: "Send", exact: true })).toBeInViewport();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(320);
  await page.setViewportSize({ width: 393, height: 852 });
  await page.getByRole("button", { name: "Notices", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Notices" })).toBeVisible();
  await expect(page.getByText("Private scheduled result")).toBeVisible();
  expect(noticeLoads).toBeGreaterThan(0);
  await expect(page.getByText("Retained thread")).toHaveCount(0);
  await page.getByRole("button", { name: "Back to chat" }).click();
  await expect(prompt).toBeVisible();
  await expect(history.getByRole("button", { name: "What is on the agenda?" })).toBeHidden();
  await expect(prompt).toBeInViewport();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(393);
  await history.getByText("History", { exact: true }).click();
  await page.getByRole("button", { name: "What is on the agenda?", exact: true }).click();
  await expect(page.getByText("A synthetic agenda answer")).toBeVisible();
  const agentSelector = page.getByRole("combobox", { name: "Agent", exact: true });
  await expect(agentSelector.getByRole("option", { name: "Elephant", exact: true })).toHaveAttribute("value", "elephant");
  await agentSelector.selectOption("beaver");
  await prompt.fill("Find the warranty");
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page.getByText("Synthetic answer from Beaver")).toBeVisible();
  await page.reload();
  await expect(page.getByText("A synthetic agenda answer")).toBeVisible();
  await expect(page.getByText("Synthetic answer from Beaver")).toBeVisible();
  const chatAxe = await new AxeBuilder({ page }).include(".chats-agent-request")
    .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]).analyze();
  await testInfo.attach("private-chats-mobile.png", { body: await page.screenshot(), contentType: "image/png" });
  expect(chatAxe.violations).toEqual([]);
  await page.getByRole("button", { name: "New chat", exact: true }).click();
  await expect(page.getByText("Synthetic answer from Beaver")).toHaveCount(0);
  await page.getByRole("button", { name: "Open navigation" }).click();
  const mobile = page.getByRole("navigation", { name: "Mobile navigation" });
  await expect(mobile.getByRole("link", { name: "Agenda", exact: true })).toBeVisible();
  await expect(mobile.locator('a[href="/inbox"]')).toHaveCount(0);
  await expect(mobile.getByRole("link", { name: "Chats", exact: true })).toBeVisible();

  await mobile.getByRole("link", { name: "Chats", exact: true }).click();
  await page.getByRole("navigation", { name: "Chats" }).getByRole("link", { name: "Agents", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Owl", exact: true })).toBeVisible();
  await page.goto("/agents/automations");
  await expect(page).toHaveURL(/\/administration\/automations$/);
  await page.getByRole("button", { name: /^Agenda summary/ }).click();
  await page.getByRole("button", { name: "Pause", exact: true }).click();
  expect(automationState).toBe("enabled");
  await page.getByRole("button", { name: "Confirm Pause", exact: true }).click();
  await expect(page.getByText("Paused", { exact: true })).toBeVisible();
  await expect(page.getByText("The start window passed")).toBeVisible();
  await page.getByRole("button", { name: "Retry", exact: true }).click();
  expect(retried).toBe(false);
  await page.getByRole("button", { name: "Confirm retry" }).click();
  await expect(page.getByText("Pending", { exact: false })).toBeVisible();
  await expect(page.getByRole("button", { name: "Retry", exact: true })).toHaveCount(0);
  await page.getByText("Review draft", { exact: true }).click();
  await expect(page.getByText("A private draft for the creator.")).toBeVisible();
  await page.getByRole("button", { name: "Publish to the creator’s notices" }).click();
  expect(published).toBe(false);
  await page.getByRole("button", { name: "Confirm publication to the creator’s notices" }).click();
  await expect(page.getByText("Published to Notices")).toBeVisible();
  await expect(page.getByRole("button", { name: "Publish to the creator’s notices" })).toHaveCount(0);
  await page.getByRole("button", { name: "Schedule an Agenda summary" }).click();
  await page.getByLabel("Daily time").fill("08:15");
  await page.getByLabel("Time zone").fill("Europe/Madrid");
  await page.getByRole("button", { name: "Preview times" }).click();
  await expect(page.getByRole("heading", { name: "Next scheduled times" })).toBeVisible();
  expect(newSchedule).toBe(false);
  await page.getByRole("button", { name: "Save schedule" }).click();
  await expect(page.getByText("Disabled", { exact: true })).toBeVisible();
  await page.getByText("Permissions", { exact: true }).click();
  const source = page.locator("li").filter({ hasText: "Read Agenda" });
  await expect(source).toContainText("Denied");
  await source.getByRole("button", { name: "Allow", exact: true }).click();
  expect(sourceGranted).toBe(false);
  await source.getByRole("button", { name: "Confirm permission" }).click();
  await expect(source).toContainText("Allowed");
  await page.getByRole("button", { name: "Remove schedule", exact: true }).click();
  expect(newSchedule).toBe(true);
  await page.getByRole("button", { name: "Confirm Remove schedule", exact: true }).click();
  await expect(page.getByRole("button", { name: /08:15/ })).toHaveCount(0);
});

test("a child sees the disclosure before sending and a manager can only read the child chat", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const adult = { userId: "22222222-2222-4222-8222-222222222222", memberId: "11111111-2222-4222-8222-222222222222", name: "Manager", role: "Adult", isManager: true };
  const child = { userId: "33333333-3333-4333-8333-333333333333", memberId: "11111111-3333-4333-8333-333333333333", name: "Test child", role: "Child", isManager: false };
  const thread = "aaaaaaa1-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
  const disclosure = "Managers in your household can read your chats. Only you can write in them.";
  const text = "When is the trip?";
  const request = { id: "request", status: "completed", agent: "owl", answer: "The trip is on Sunday.", contributions: [] };
  let actor = child;
  let sent = false;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "child-disclosure-fixture"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const url = new URL(route.request().url());
    const path = url.pathname;
    const method = route.request().method();
    if (path === "/api/agent-conversations/disclosure") {
      expect(actor).toBe(child);
      await route.fulfill({ json: { revision: "child-chat-v1", text: disclosure } });
      return;
    }
    if (path === "/api/agent-requests" && method === "POST") {
      expect(actor).toBe(child);
      expect(route.request().postDataJSON()).toEqual({ text, agent: "owl", childDisclosureRevision: "child-chat-v1" });
      sent = true;
      await route.fulfill({ status: 202, json: { id: request.id, status: "queued", conversationId: thread } });
      return;
    }
    if (path.startsWith("/api/agent-conversations")) {
      expect(method).toBe("GET");
      const managed = url.searchParams.get("childId");
      if (managed) expect(managed).toBe(child.memberId);
      const visible = sent && (actor === child || !!managed);
      if (path === "/api/agent-conversations") {
        await route.fulfill({ json: visible ? [{ id: thread, title: text, updatedAt: "2026-12-22T09:00:00Z" }] : [] });
      } else {
        expect(visible).toBe(true);
        await route.fulfill({ json: { id: thread, hasOlder: false, turns: [{ text, request, createdAt: "2026-12-22T09:00:00Z" }] } });
      }
      return;
    }
    const replies: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId: actor.userId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [adult, child].map(member => ({
        ...member, familyId, authUserId: member.userId, isCurrentUser: actor === member, hasAccount: true,
      })),
      "/api/agents": [{ id: "owl", enabled: true, tools: [], delegates: [] }],
      "/api/chats": [],
      "/api/home/action-offers/": [],
      "/api/agent-requests/request": request,
    };
    const body = replies[path];
    await route.fulfill(body === undefined ? { status: 404 } : { json: body });
  });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/chats");
  await expect(page.getByText(disclosure)).toBeVisible();
  await page.getByRole("textbox", { name: "Your question" }).fill(text);
  await expect(page.getByRole("button", { name: "Send", exact: true })).toBeDisabled();
  await page.getByRole("checkbox", { name: "I have read who can see this chat." }).check();
  await page.getByRole("button", { name: "Send", exact: true }).click();
  await expect(page.getByText(request.answer)).toBeVisible();
  await expect(page.getByText(disclosure)).toBeVisible();

  actor = adult;
  await page.goto("/chats");
  await page.getByRole("button", { name: "Children’s chats" }).click();
  await page.getByLabel("Child", { exact: true }).selectOption(child.memberId);
  await page.getByRole("navigation", { name: "History" }).getByText("History", { exact: true }).click();
  await page.getByRole("button", { name: text }).click();
  await expect(page.getByText(request.answer)).toBeVisible();
  await expect(page.getByText("You can view these conversations. Only the child can write in them.")).toBeVisible();
  await expect(page.getByRole("textbox", { name: "Your question" })).toBeHidden();
  await expect(page.getByRole("button", { name: "Cancel request" })).toHaveCount(0);
});
