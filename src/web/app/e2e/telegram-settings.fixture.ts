import { randomUUID } from "node:crypto";
import AxeBuilder from "@axe-core/playwright";
import { expect, type Page, type TestInfo } from "@playwright/test";
import type { Assistance, DailySummary, Integration, Setup } from "../src/features/settings/telegram/types";

// The Telegram answers are synthetic. The backend is checked apart, on PostgreSQL.
export async function exerciseTelegramSettings(page: Page, info: TestInfo) {
  const familyId = await page.evaluate(() => localStorage.getItem("dm_family_id"));
  const token = await page.evaluate(() => localStorage.getItem("dm_access_token"));
  const response = await page.request.get(`/api/families/${familyId}/members`, { headers: { Authorization: `Bearer ${token}` } });
  const directory = await response.json() as { members?: { memberId: string; isCurrentUser: boolean }[] } | { memberId: string; isCurrentUser: boolean }[];
  const person = (Array.isArray(directory) ? directory : directory.members!).find(member => member.isCurrentUser)!;

  const group = "-1009007199254", humanId = "8000000001", challengeId = randomUUID(), pairingId = randomUUID(), bindingId = randomUUID();
  const command = "/link@fixture_bot SYNTHETIC-ONE-USE-COMMAND";
  const integration: Integration = {
    enabled: true, canManage: true, pairing: null, bindings: [], ownChallenge: null,
    documentAnswers: { available: true, enabled: false, revision: 0, disclosureRevision: 1, familyPdfIntakeApproved: false },
  };
  const setup: Setup = { botUsername: "fixture_bot", suggestedChatId: null, suggestedChatTitle: null, receiverConnected: true, botAdministrator: null, problem: null };
  const assistance: Assistance = { allowed: false, reason: null, timeZone: "Europe/Madrid", disclosureRevision: "synthetic", models: [{ name: "home", hosting: "Local", model: "home-model" }] };
  let daily: DailySummary = { grantRevision: null, jobRevision: null, atLocal: null, publishing: false, nextAtUtc: null, lastState: null, lastReason: null };
  const writes: string[] = [];
  let fail = false;

  const pattern = /\/api\/families\/[^/]+\/telegram(?:\/|\?|$)/;
  await page.route(pattern, async route => {
    const request = route.request(), method = request.method();
    const path = new URL(request.url()).pathname.split("/telegram")[1];
    const body = request.postDataJSON() as Record<string, unknown> | null;
    const answer = (value: unknown, status = 200) => route.fulfill({ status, contentType: "application/json", body: JSON.stringify(value) });
    if (method === "GET") {
      if (path === "" && fail) return answer({ code: "telegram_unavailable" }, 503);
      const reads: Record<string, unknown> = { "": integration, "/setup": setup, "/assistance": assistance, "/shared-agenda": daily };
      return answer(reads[path]);
    }
    writes.push(`${method} ${path}`);
    if (path === "/pairing" && method === "POST") {
      expect(body).toEqual({ chatId: group });
      integration.pairing = { id: pairingId, botId: "9000000001", botUsername: "fixture_bot", chatId: group, chatTitle: "Synthetic family", state: "Draft", reason: "audience_unverified", generation: 1 };
      setup.botAdministrator = true;
    } else if (path === "/pairing") {
      Object.assign(integration, { pairing: null, bindings: [] });
      Object.assign(assistance, { allowed: false });
    } else if (path === "/identity/challenge") {
      integration.ownChallenge = { id: challengeId, expiresAtUtc: new Date(Date.now() + 600_000).toISOString(), observedTelegramUserId: null };
      return answer({ challengeId, instruction: command, expiresAtUtc: integration.ownChallenge.expiresAtUtc });
    } else if (path === "/identity/confirm") {
      expect(body).toEqual({ challengeId });
      Object.assign(integration, { bindings: [{ id: bindingId, personId: person.memberId, telegramUserId: humanId, isOwn: true }], ownChallenge: null });
    } else if (path === "/audience") {
      expect(body).toEqual({ bindingIds: [bindingId] });
      Object.assign(integration.pairing!, { state: "Verified", reason: null, generation: 2 });
    } else if (path === "/assistance") {
      expect(body).toEqual({ pairingId, pairingGeneration: 2, disclosureRevision: assistance.disclosureRevision, allow: !assistance.allowed });
      Object.assign(assistance, { allowed: !assistance.allowed, reason: null });
      daily = { ...daily, grantRevision: 1, publishing: assistance.allowed && daily.publishing };
    } else if (path === "/document-answers") {
      const documents = integration.documentAnswers!;
      expect(body).toMatchObject({ pairingId, expectedRevision: documents.revision, enabled: !documents.enabled });
      Object.assign(documents, { enabled: !documents.enabled, familyPdfIntakeApproved: !documents.enabled, revision: documents.revision + 1 });
    } else if (path === "/shared-agenda") {
      expect(body).toMatchObject({ pairingId, expectedGrantRevision: daily.grantRevision, expectedJobRevision: daily.jobRevision, consentToSharedAgenda: false });
      const publishing = body?.publish === true;
      daily = { ...daily, jobRevision: (daily.jobRevision ?? 0) + 1, atLocal: String(body?.atLocal), publishing, nextAtUtc: publishing ? "2030-01-02T08:30:00Z" : null };
    }
    return answer({ id: pairingId, state: "Saved" });
  });

  const check = async (label: string) => {
    await expect(page.locator(".telegram-card").first()).toBeVisible();
    await page.addStyleTag({ content: "*, *::before, *::after { transition: none !important; animation: none !important; }" });
    const report = await new AxeBuilder({ page }).include(".telegram-settings").withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"]).analyze();
    expect(report.violations).toEqual([]);
    await info.attach(`telegram-${label}.png`, { body: await page.locator(".telegram-settings").screenshot(), contentType: "image/png" });
  };

  try {
    await page.setViewportSize({ width: 1440, height: 960 });
    await page.goto("/settings?tab=telegram");

    // Three steps, one at a time.
    await expect(page.getByText("Waiting for you to add the bot…")).toBeVisible();
    await expect(page.getByRole("button", { name: "Give me a code" })).toHaveCount(0);
    Object.assign(setup, { suggestedChatId: group, suggestedChatTitle: "Synthetic family" });
    await page.reload();
    await check("group");
    await page.getByRole("button", { name: "Use “Synthetic family”" }).click();
    await page.getByRole("button", { name: "Give me a code" }).click();
    await expect(page.getByText(command, { exact: true })).toBeVisible();
    integration.ownChallenge!.observedTelegramUserId = humanId;
    await page.getByRole("button", { name: "That is me" }).click({ timeout: 15_000 });
    await check("everyone");
    await page.getByRole("button", { name: "Only the bot and I are in the group" }).click();

    // One decision is enough to use the bot.
    await expect(page.getByRole("heading", { name: "Synthetic family" })).toBeVisible();
    const help = page.getByRole("region", { name: "Let the bot help you" });
    await expect(help.getByText("home-model processes it, in your installation.")).toBeVisible();
    await expect(page.getByRole("region", { name: "Daily Agenda summary" })).toHaveCount(0);
    await help.getByRole("button", { name: "Turn on" }).evaluate((button: HTMLButtonElement) => { button.click(); button.click(); });
    await expect(help.getByText("On.", { exact: true })).toBeVisible();
    expect(writes.filter(write => write === "PUT /assistance")).toHaveLength(1);

    const documents = page.getByRole("region", { name: "Family documents" });
    await documents.getByRole("button", { name: "Turn on" }).click();
    await documents.getByRole("button", { name: "Turn off" }).click();
    await expect(documents.getByText("Off.", { exact: true })).toBeVisible();

    const summary = page.getByRole("region", { name: "Daily Agenda summary" });
    await summary.getByLabel("Time").fill("09:30");
    await summary.getByRole("button", { name: "Turn on" }).click();
    await expect(summary.getByText(/^Next:/)).toBeVisible();
    await check("ready");

    // A change of model asks again.
    Object.assign(assistance, { allowed: false, reason: "consent_review_required", disclosureRevision: "another" });
    await page.reload();
    await expect(help.getByText("The model or the group changed. Turn it on again.")).toBeVisible();
    await help.getByRole("button", { name: "Turn on" }).click();
    await help.getByRole("button", { name: "Turn off" }).click();
    await expect(help.getByText("Off.", { exact: true })).toBeVisible();

    fail = true;
    await page.reload();
    await expect(page.getByRole("alert")).toBeVisible();
    fail = false;
    await page.getByRole("button", { name: "Try again" }).click();
    await expect(page.getByRole("alert")).toHaveCount(0);

    await page.setViewportSize({ width: 390, height: 844 });
    await check("phone");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1)).toBe(true);
    await page.getByText("Change", { exact: true }).click();
    page.once("dialog", dialog => void dialog.accept());
    await page.getByRole("button", { name: "Unlink the group" }).click();
    await expect(page.getByRole("button", { name: "Use “Synthetic family”" })).toBeVisible();
  } finally {
    await page.unroute(pattern);
    await page.setViewportSize({ width: 1440, height: 960 });
  }
}
