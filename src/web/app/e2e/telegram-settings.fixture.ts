import type { Setup, SharedAgendaSettings } from "../src/features/settings/telegram/types";
import { randomUUID } from "node:crypto";
import AxeBuilder from "@axe-core/playwright";
import { expect, type Page, type TestInfo } from "@playwright/test";

// UI contract evidence only: Telegram responses below are synthetic. Backend
// authorization/proofs are exercised separately on real PostgreSQL, never here.
export async function exerciseTelegramSettings(page: Page, info: TestInfo) {
  const familyId = await page.evaluate(() => localStorage.getItem("dm_family_id"));
  const token = await page.evaluate(() => localStorage.getItem("dm_access_token"));
  expect(familyId).toBeTruthy();
  const membersResponse = await page.request.get(`/api/families/${familyId}/members`, { headers: { Authorization: `Bearer ${token}` } });
  expect(membersResponse.ok()).toBeTruthy();
  const directory = await membersResponse.json() as { members?: { memberId: string; isCurrentUser: boolean }[] } | { memberId: string; isCurrentUser: boolean }[];
  const members = Array.isArray(directory) ? directory : directory.members!;
  const person = members.find(x => x.isCurrentUser)!; expect(person).toBeTruthy();
  const groupId = "-9007199254740993"; const humanId = "8000000001";
  const pairId = randomUUID(), bindingId = randomUUID(), challengeId = randomUUID(), grantId = randomUUID(), planId = randomUUID(), jobId = randomUUID();
  const integration = { enabled: true, canManage: true, pairing: null as null | { id: string; botId: string; botUsername: string; chatId: string; chatTitle: string; state: string; reason: string | null; generation: number }, bindings: [] as { id: string; personId: string; telegramUserId: string; isOwn: boolean }[], ownChallenge: null as null | { id: string; expiresAtUtc: string; observedTelegramUserId: string | null } };
  const shoppingAction = { available: true, enabled: false, revision: 0 };
  const documentAnswers = { available: true, enabled: false, revision: 0, disclosureRevision: 1, familyPdfIntakeApproved: false };
  let shoppingWrites = 0;
  let documentAnswerWrites = 0;
  const setup: Setup = { botUsername: "fixture_bot", suggestedChatId: groupId, receiverConnected: true, botAdministrator: true, problem: null,
    resources: [{ id: planId, label: "Synthetic shared Plan", capabilities: ["Agenda"] }], resourcesTruncated: false };
  const disclosures = { revision: "synthetic-current-disclosure", explanation: "Synthetic UI contract disclosure, not a live Telegram receipt.", providers: [{ id: "synthetic-provider", name: "Home model", hosting: "Local", model: "synthetic-model" }], inboxCaptureUrl: "http://fixture.invalid/inbox" };
  let grant: null | Record<string, unknown> = null;
  let jobs: Record<string, unknown>[] = [];
  let sharedWrites = 0;
  let shared: SharedAgendaSettings = {
    timeZone: "Europe/Madrid", grantId: null as string | null, grantRevision: null as number | null,
    consentCurrent: false, consentReason: null, jobId: null as string | null, jobRevision: null as number | null,
    atLocal: null as string | null, publishing: false, nextAtUtc: null as string | null,
    lastState: null, lastReason: null, existingPublicationName: null, assistantAllowed: false,
  };
  let enables = 0, replacements = 0, failStatus = false, failActivation = false;
  let zoneWrites = 0;
  const zonePath = `/api/families/${familyId}/settings/time-zone`;
  await page.route(zonePath, async route => {
    expect(route.request().method()).toBe("PUT");
    expect(route.request().postDataJSON()).toEqual({ timeZoneId: "Europe/Madrid" });
    zoneWrites++;
    const response = await route.fetch();
    expect(response.ok()).toBeTruthy();
    const result = await response.json() as { timeZoneId: string };
    shared = { ...shared, timeZone: result.timeZoneId };
    await route.fulfill({ response, json: result });
  });
  const pattern = /\/api\/families\/[^/]+\/telegram(?:\/|\?|$)/;
  await page.route(pattern, async route => {
    const request = route.request(), url = new URL(request.url()), suffix = url.pathname.split("/telegram")[1], method = request.method();
    const body = method === "GET" || method === "DELETE" ? null : request.postDataJSON() as Record<string, unknown>;
    const answer = (value: unknown, status = 200) => route.fulfill({ status, contentType: "application/json", body: JSON.stringify(value) });
    if (method === "GET") {
      if (suffix === "" && failStatus) { failStatus = false; return answer({ code: "telegram_unavailable" }, 503); }
      if (suffix === "") return answer({ ...integration, shoppingAction, documentAnswers });
      if (suffix === "/setup") return answer(setup);
      if (suffix === "/read-grant") return answer({ canManage: integration.canManage, disclosures, grant });
      if (suffix === "/jobs") return answer({ canManage: integration.canManage, jobs });
      if (suffix === "/shared-agenda") {
        const preview = url.searchParams.get("previewAtLocal");
        return answer(preview === "09:30" ? { ...shared, nextAtUtc: "2030-01-02T08:30:00Z" } : shared);
      }
    }
    if (suffix === "/pairing" && method === "POST") {
      expect(body?.chatId).toBe(groupId);
      integration.pairing = { id: pairId, botId: "9000000001", botUsername: "fixture_bot", chatId: groupId, chatTitle: "Synthetic family group", state: "Draft", reason: "audience_unverified", generation: 1 };
      return answer({ id: pairId, state: "Draft" });
    }
    if (suffix === "/identity/challenge") {
      integration.ownChallenge = { id: challengeId, expiresAtUtc: new Date(Date.now() + 600_000).toISOString(), observedTelegramUserId: null };
      return answer({ challengeId, instruction: "/link@fixture_bot SYNTHETIC-ONE-USE-COMMAND", expiresAtUtc: integration.ownChallenge.expiresAtUtc });
    }
    if (suffix === "/identity/confirm") {
      expect(body).toEqual({ challengeId });
      integration.bindings = [{ id: bindingId, personId: person.memberId, telegramUserId: humanId, isOwn: true }]; integration.ownChallenge = null;
      return answer({ id: bindingId, state: "Confirmed" });
    }
    if (suffix === "/audience") {
      expect(body).toEqual({ bindingIds: [bindingId] }); integration.pairing!.state = "Verified"; integration.pairing!.reason = null; integration.pairing!.generation++;
      return answer({ id: pairId, state: "Verified" });
    }
    if (suffix === "/shopping-action" && method === "PUT") {
      expect(body).toEqual({ pairingId: pairId, pairingGeneration: integration.pairing?.generation,
        expectedRevision: shoppingAction.revision, enabled: !shoppingAction.enabled });
      shoppingWrites++;
      shoppingAction.enabled = !shoppingAction.enabled;
      shoppingAction.revision++;
      return answer({ id: pairId, state: shoppingAction.enabled ? "Enabled" : "Revoked" });
    }
    if (suffix === "/document-answers" && method === "PUT") {
      expect(body).toEqual({ pairingId: pairId, pairingGeneration: integration.pairing?.generation,
        expectedRevision: documentAnswers.revision, enabled: !documentAnswers.familyPdfIntakeApproved,
        disclosureRevision: documentAnswers.disclosureRevision });
      documentAnswerWrites++;
      documentAnswers.enabled = body?.enabled === true;
      documentAnswers.familyPdfIntakeApproved = documentAnswers.enabled;
      documentAnswers.revision++;
      return answer({ id: pairId, state: documentAnswers.enabled ? "Enabled" : "Revoked" });
    }
    if (suffix === "/shared-agenda" && method === "PUT") {
      sharedWrites++;
      expect(body?.pairingId).toBe(pairId);
      expect(body?.pairingGeneration).toBe(integration.pairing?.generation);
      expect(body?.expectedGrantRevision).toBe(shared.grantRevision);
      expect(body?.expectedJobRevision).toBe(shared.jobRevision);
      expect(body?.expectedTimeZone).toBe(shared.timeZone);
      if (failActivation) { failActivation = false; return answer({ code: "configuration_changed" }, 409); }
      expect(body?.consentToSharedAgenda).toBe(!shared.consentCurrent);
      expect(body).not.toHaveProperty("resourceIds");
      const at = String(body?.atLocal);
      const publish = body?.publish === true;
      shared = { ...shared, grantId: shared.grantId ?? randomUUID(), grantRevision: 1,
        consentCurrent: true, jobId: shared.jobId ?? randomUUID(), jobRevision: (shared.jobRevision ?? 0) + 1,
        atLocal: at, publishing: publish, nextAtUtc: publish ? "2030-01-02T08:30:00Z" : null };
      return answer({ id: shared.jobId, state: publish ? "Enabled" : "Paused" });
    }
    if (suffix === "/shared-agenda/assistant" && method === "PUT") {
      expect(body).toEqual({ grantId: shared.grantId, expectedGrantRevision: shared.grantRevision,
        disclosureRevision: disclosures.revision, allow: !shared.assistantAllowed });
      shared = { ...shared, assistantAllowed: !shared.assistantAllowed, grantRevision: shared.grantRevision! + 1 };
      return answer({ id: shared.grantId, state: shared.assistantAllowed ? "Allowed" : "Withdrawn" });
    }
    if (suffix === "/shared-agenda/replace" && method === "POST") {
      replacements++;
      expect(body).toEqual({
        pairingId: pairId, pairingGeneration: integration.pairing?.generation,
        legacyJobId: shared.legacyPublication?.id, expectedLegacyRevision: shared.legacyPublication?.revision,
        expectedGrantId: shared.grantId, expectedGrantRevision: shared.grantRevision,
        expectedJobId: shared.jobId, expectedJobRevision: shared.jobRevision,
        disclosureRevision: disclosures.revision, expectedTimeZone: shared.timeZone, consentToSharedAgenda: false,
        confirmReplacement: true, atLocal: "09:30",
      });
      const legacy = jobs.find(job => job.id === shared.legacyPublication?.id)!;
      legacy.state = "Revoked";
      legacy.reason = "legacy_agenda_replaced";
      shared = { ...shared, atLocal: "09:30", publishing: true, nextAtUtc: "2030-01-02T08:30:00Z",
        legacyPublication: null, legacyTransitionBlock: null, existingPublicationName: null };
      return answer({ id: shared.jobId, state: "Enabled" });
    }
    if (shared.jobId && suffix === `/jobs/${shared.jobId}/pause`) {
      expect(body?.expectedRevision).toBe(shared.jobRevision);
      shared = { ...shared, publishing: false, nextAtUtc: null, jobRevision: shared.jobRevision! + 1 };
      return answer({ id: shared.jobId, state: "Paused" });
    }
    if (suffix === "/read-grant" && method === "POST") {
      expect(body?.capabilities).toEqual(["Agenda"]); expect(body?.resourceIds).toEqual([planId]); expect(body?.allSharedResources).toBe(false);
      expect(body?.acknowledgeExternalProcessing).toBe(true); expect(body?.disclosureRevision).toBe(disclosures.revision);
      grant = { id: grantId, ...body, expiresAtUtc: new Date(Date.now() + 86400_000).toISOString(), isCurrent: true, reason: null };
      return answer({ id: grantId, state: "Granted" });
    }
    if (suffix === "/jobs" && method === "POST") {
      expect(body?.grantId).toBe(grantId); expect(body?.resourceIds).toEqual([planId]); expect(body?.atLocal).toBe("09:00");
      jobs = [{ ...body, id: jobId, producer: "DailyAgenda", state: "Disabled", reason: null, revision: 1, nextAtUtc: "2030-01-02T08:00:00Z", lastState: null, lastReason: null, lastAtUtc: null }];
      return answer({ id: jobId, state: "Disabled" });
    }
    if (suffix === `/jobs/${jobId}` && method === "PUT") {
      expect(body?.expectedRevision).toBe(jobs[0].revision);
      jobs[0] = { ...jobs[0], ...body, state: "Disabled", reason: "configuration_changed", revision: Number(jobs[0].revision) + 1 };
      return answer({ id: jobId, state: "Disabled" });
    }
    if (suffix === `/jobs/${jobId}/enable`) {
      expect(body?.expectedRevision).toBe(jobs[0].revision); expect(body?.acknowledgeExternalProcessing).toBe(true); expect(body?.disclosureRevision).toBe(disclosures.revision);
      enables++; jobs[0].state = "Enabled"; jobs[0].reason = null; jobs[0].revision = Number(jobs[0].revision) + 1;
      return answer({ id: jobId, state: "Enabled" });
    }
    if (suffix === `/jobs/${jobId}/pause`) { jobs[0].state = "Paused"; jobs[0].revision = Number(jobs[0].revision) + 1; return answer({ id: jobId, state: "Paused" }); }
    if (suffix === `/jobs/${jobId}` && method === "DELETE") { jobs[0].state = "Revoked"; jobs[0].revision = Number(jobs[0].revision) + 1; return answer({ id: jobId, state: "Revoked" }); }
    throw new Error(`Unexpected synthetic Telegram UI request: ${method} ${suffix}`);
  });
  const audit = async (label: string) => {
    const original = await page.evaluate(() => ({ theme: document.documentElement.getAttribute("data-theme"), lh: document.documentElement.getAttribute("data-lh-theme") }));
    for (const theme of ["light", "dark"]) {
      await page.evaluate(value => { document.documentElement.setAttribute("data-theme", value); document.documentElement.setAttribute("data-lh-theme", value); }, theme);
      // Colour transitions would otherwise be sampled mid-flight and report blended, low-contrast colours.
      await page.addStyleTag({ content: "*, *::before, *::after { transition: none !important; animation: none !important; }" });
      await page.evaluate(() => new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
      const report = await new AxeBuilder({ page }).include(".telegram-settings").withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"]).analyze();
      await info.attach(`telegram-synthetic-${label}-${theme}-axe.json`, { body: JSON.stringify(report), contentType: "application/json" });
      expect(report.violations).toEqual([]);
    }
    await page.evaluate(value => { for (const [key, theme] of [["data-theme", value.theme], ["data-lh-theme", value.lh]]) { if (theme) document.documentElement.setAttribute(key!, theme); else document.documentElement.removeAttribute(key!); } }, original);
  };
  try {
    await page.setViewportSize({ width: 1440, height: 960 }); await page.goto("/settings?tab=telegram");
    const tab = page.getByRole("tab", { name: "Telegram", exact: true });
    await tab.focus(); await tab.press("ArrowRight");
    await expect(page.getByRole("tab", { name: "About", exact: true })).toHaveAttribute("aria-selected", "true");
    await page.getByRole("tab", { name: "About", exact: true }).press("ArrowLeft"); await expect(tab).toBeFocused();
    await expect(page.getByRole("heading", { name: "Private group", exact: true })).toBeVisible();
    await page.getByText("Existing Telegram settings and jobs", { exact: true }).click();
    await expect(page.getByRole("button", { name: "Issue shared read permission" })).toBeDisabled();
    await page.getByText("Existing Telegram settings and jobs", { exact: true }).click();
    await audit("initial");
    await page.getByRole("button", { name: "Prepare group connection" }).click();
    await expect(page.getByRole("region", { name: "Household access in Telegram" }).getByText("Synthetic family group", { exact: true })).toBeVisible();
    await page.getByRole("button", { name: "Link my Telegram account" }).click();
    await expect(page.getByLabel("One-use group command")).toHaveValue("/link@fixture_bot SYNTHETIC-ONE-USE-COMMAND");
    integration.ownChallenge!.observedTelegramUserId = humanId;
    await page.getByRole("button", { name: "Refresh status" }).click();
    await expect(page.getByRole("button", { name: "Confirm my identity" })).toBeDisabled();
    await page.getByLabel("I posted that command myself", { exact: false }).check(); await page.getByRole("button", { name: "Confirm my identity" }).click();
    await page.getByRole("group", { name: "People with a proved identity" }).getByRole("checkbox").check();
    await page.getByLabel("These are all the humans", { exact: false }).check(); await page.getByRole("button", { name: "Verify the complete audience" }).click();
    await expect(page.getByRole("heading", { name: "Household access in Telegram" })).toBeVisible();
    const sharing = page.getByRole("region", { name: "Household access in Telegram" });
    await expect(sharing.getByText("Synthetic family group", { exact: false })).toBeVisible();
    const usage = page.getByText("How to use the bot in the group", { exact: true });
    await usage.click();
    await expect(page.getByText("@fixture_bot ayuda", { exact: true })).toBeVisible();
    await expect(page.getByText("@fixture_bot ¿Qué tenemos en el inventario?", { exact: true })).toBeVisible();
    await expect(page.getByText("@fixture_bot guarda para la familia: Menú enero", { exact: true })).toBeVisible();
    await expect(page.getByText("@fixture_bot guarda en privado: Contrato", { exact: true })).toBeVisible();
    await expect(page.getByText("@fixture_bot guarda y permite buscar para la familia: Menú enero", { exact: true })).toBeVisible();
    await usage.click();
    const documents = page.getByRole("region", { name: "Family documents in Telegram" });
    await expect(documents.getByText(/save and index PDFs that linked members attach/)).toBeVisible();
    await expect(documents.getByText("PDF saving and local document answers are off.")).toBeVisible();
    documentAnswers.enabled = true;
    documentAnswers.revision++;
    await page.getByRole("button", { name: "Refresh status" }).click();
    await expect(documents.getByText("Local answers are approved. Review the expanded scope to allow PDF saving and indexing.")).toBeVisible();
    await documents.getByRole("button", { name: "Allow PDF saving and local answers" })
      .evaluate((button: HTMLButtonElement) => { button.click(); button.click(); });
    await expect(documents.getByText("PDF saving and local document answers are approved for this group.")).toBeVisible();
    expect(documentAnswerWrites).toBe(1);
    await page.getByRole("button", { name: "Refresh status" }).click();
    await expect(documents.getByRole("button", { name: "Turn off family documents" })).toBeVisible();
    await documents.getByRole("button", { name: "Turn off family documents" }).click();
    await expect(documents.getByText("PDF saving and local document answers are off.")).toBeVisible();
    expect(documentAnswerWrites).toBe(2);
    expect(sharedWrites).toBe(0);
    await sharing.getByLabel("Time in Europe/Madrid").fill("09:30");
    await sharing.getByLabel("Publish a daily Agenda summary").check();
    await expect(sharing.getByText(/Next scheduled time/)).toBeVisible();
    const activate = sharing.getByRole("button", { name: "Activate household access" });
    await expect(activate).toBeDisabled();
    await sharing.getByLabel("I allow the verified group", { exact: false }).check();
    await activate.evaluate((button: HTMLButtonElement) => { button.click(); button.click(); });
    await expect(sharing.getByText("Household read access is active for this group.")).toBeVisible();
    expect(sharedWrites).toBe(1);
    await expect(sharing.getByText(/next scheduled time/i)).toBeVisible();
    await sharing.getByRole("button", { name: "Pause automatic summary" }).click();
    await expect(sharing.getByText("Household read access is active for this group.")).toBeVisible();
    await expect(sharing.getByText(/What’s left to buy/)).toBeVisible();
    await expect(sharing.getByRole("button", { name: "Pause automatic summary" })).toHaveCount(0);
    const assistant = page.getByRole("region", { name: "Written questions and requests" });
    await expect(assistant.getByText("Home model · synthetic-model · Local")).toBeVisible();
    const allow = assistant.getByRole("button", { name: "Allow the assistant" });
    await expect(allow).toBeDisabled();
    await assistant.getByRole("checkbox").check();
    await allow.click();
    await expect(assistant.getByText("The assistant can interpret what the group writes to the bot.")).toBeVisible();
    await audit("assistant-permission");
    await assistant.getByRole("button", { name: "Withdraw the assistant permission" }).click();
    await expect(allow).toBeVisible();
    await expect(sharing.getByText("Household read access is active for this group.")).toBeVisible();
    await page.getByText("Existing Telegram settings and jobs", { exact: true }).click();
    await page.getByRole("checkbox", { name: "Agenda", exact: true }).check();
    await page.getByRole("radio", { name: "Only resources I select" }).check(); await page.getByRole("checkbox", { name: "Synthetic shared Plan" }).check();
    await page.getByLabel("I authorise this scope", { exact: false }).check(); await page.getByRole("button", { name: "Issue shared read permission" }).click();
    await page.getByRole("button", { name: "New Daily Agenda job" }).click();
    await page.getByRole("radio", { name: "Only resources I select" }).check(); await page.getByRole("checkbox", { name: "Synthetic shared Plan" }).check();
    await audit("job-editor");
    await page.getByRole("button", { name: "Create disabled job" }).click();
    let row = page.getByRole("article").filter({ has: page.getByRole("heading", { name: "Daily family agenda", exact: true }) });
    await expect(row.getByRole("button", { name: "Enable this job" })).toBeDisabled(); expect(enables).toBe(0);
    await row.getByRole("checkbox").check(); await row.getByRole("button", { name: "Enable this job" }).click();
    await expect(row.getByRole("button", { name: "Pause", exact: true })).toBeVisible(); expect(enables).toBe(1);
    await row.getByRole("button", { name: "Edit", exact: true }).click(); await row.getByLabel("Job name").fill("Edited synthetic agenda");
    await row.getByRole("button", { name: "Save and disable" }).click();
    row = page.getByRole("article").filter({ has: page.getByRole("heading", { name: "Edited synthetic agenda", exact: true }) });
    await expect(row.getByRole("button", { name: "Enable this job" })).toBeDisabled(); expect(enables).toBe(1);
    await row.getByRole("checkbox").check(); await row.getByRole("button", { name: "Enable this job" }).click();
    await row.getByRole("button", { name: "Pause", exact: true }).click();
    await expect(row.getByRole("button", { name: "Enable this job" })).toBeDisabled();
    jobs[0].lastState = "Uncertain"; jobs[0].lastReason = "partial_uncertain"; jobs[0].lastAtUtc = new Date().toISOString();
    await page.getByRole("button", { name: "Refresh status" }).click(); await expect(row).toContainText("Uncertain; no automatic resend");
    failStatus = true; await page.getByRole("button", { name: "Refresh status" }).click(); await expect(page.getByRole("alert")).toContainText("Telegram could not be verified");
    await page.getByRole("button", { name: "Refresh status" }).click(); await expect(page.getByRole("alert")).toHaveCount(0);
    await page.setViewportSize({ width: 390, height: 844 });
    const shopping = page.getByRole("region", { name: "Add shopping items from Telegram" });
    const allowShopping = shopping.getByRole("button", { name: "Authorize adding shopping items" });
    await expect(allowShopping).toBeDisabled();
    await shopping.getByLabel("I authorize this shopping action in the verified group", { exact: false }).check();
    await allowShopping.evaluate((button: HTMLButtonElement) => { button.click(); button.click(); });
    await expect(shopping.getByText("Adding shopping items is authorized.")).toBeVisible();
    expect(shoppingWrites).toBe(1);
    await shopping.getByRole("button", { name: "Revoke permission to add shopping items" }).click();
    await expect(allowShopping).toBeDisabled();
    expect(shoppingWrites).toBe(2);
    await expect(sharing.getByText("Household read access is active for this group.")).toBeVisible();
    await audit("phone");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1)).toBe(true);
    await info.attach("telegram-synthetic-phone.png", { body: await page.screenshot(), contentType: "image/png" });
    page.once("dialog", dialog => dialog.accept()); await row.getByRole("button", { name: "Revoke job" }).click(); await expect(row).toContainText("Revoked");
    const legacy = { id: randomUUID(), revision: 4, name: "Synthetic ugly sweater day", atLocal: "09:00",
      timeZone: "Europe/Madrid", nextAtUtc: "2030-01-02T08:00:00Z" };
    jobs.push({ ...jobs[0], ...legacy, state: "Enabled", reason: null });
    await page.getByText("Existing Telegram settings and jobs", { exact: true }).click();
    shared = { ...shared, timeZone: null, atLocal: null, grantId: null, grantRevision: null,
      jobId: null, jobRevision: null, consentCurrent: false, legacyTransitionBlock: "multiple_legacy_agenda_publications" };
    await page.getByRole("button", { name: "Refresh status" }).click();
    await expect(sharing.getByText(/Several Agenda deliveries are enabled/)).toBeVisible();
    const zoneInput = sharing.getByLabel("Household time zone", { exact: true });
    await expect(zoneInput).toHaveValue("");
    await expect(sharing.getByRole("button", { name: /Confirm time zone/ })).toBeDisabled();
    await expect(sharing.getByRole("radio", { name: "Replace it with the Agenda summary" })).toHaveCount(0);
    shared = { ...shared, legacyPublication: legacy, legacyTransitionBlock: null, existingPublicationName: legacy.name };
    await page.getByRole("button", { name: "Refresh status" }).click();
    await expect(sharing.getByRole("heading", { name: "Current delivery" })).toBeVisible();
    await expect(sharing.getByText("“Synthetic ugly sweater day” · 09:00 · Europe/Madrid", { exact: true })).toBeVisible();
    await expect(sharing.getByText("Suggested time zone from the existing delivery: Europe/Madrid.")).toBeVisible();
    await expect(zoneInput).toHaveValue("Europe/Madrid");
    await expect(sharing.getByRole("button", { name: "Pause the existing delivery" })).toBeVisible();
    const writesBeforeZone = sharedWrites;
    await sharing.getByRole("button", { name: "Confirm time zone Europe/Madrid" }).click();
    await expect(page.getByText("Time zone saved. Review household reads and publication here before activating them.")).toBeVisible();
    await expect(sharing.getByText("Household time zone: Europe/Madrid.")).toBeVisible();
    expect(zoneWrites).toBe(1);
    expect(sharedWrites).toBe(writesBeforeZone);
    await expect(page).toHaveURL(/\/settings\?tab=telegram$/);
    failActivation = true;
    const saveReads = sharing.getByRole("button", { name: "Enable household reads only" });
    await sharing.getByLabel("I allow the verified group", { exact: false }).check();
    await saveReads.click();
    await expect(page.getByRole("alert")).toBeVisible();
    await expect(sharing.getByText("Household time zone: Europe/Madrid.")).toBeVisible();
    await expect(sharing.getByText("Household read access is active for this group.")).toHaveCount(0);
    expect(jobs.find(job => job.id === legacy.id)?.state).toBe("Enabled");
    await sharing.getByLabel("I allow the verified group", { exact: false }).check();
    await saveReads.click();
    await expect(sharing.getByText("Household read access is active for this group.")).toBeVisible();
    expect(jobs.find(job => job.id === legacy.id)?.revision).toBe(4);
    await expect(sharing.getByRole("radio", { name: "Keep the current delivery" })).toBeChecked();
    expect(replacements).toBe(0);
    await sharing.getByRole("radio", { name: "Replace it with the Agenda summary" }).check();
    await expect(sharing.getByLabel("Time in Europe/Madrid")).toHaveValue("09:00");
    await sharing.getByLabel("Time in Europe/Madrid").fill("09:30");
    await expect(sharing.getByText(/First run of the new summary/)).toBeVisible();
    const replace = sharing.getByRole("button", { name: "Replace and enable" });
    await expect(replace).toBeDisabled();
    await sharing.getByLabel(/I confirm replacing “Synthetic ugly sweater day”/).check();
    await sharing.getByRole("radio", { name: "Keep the current delivery" }).check();
    await expect(replace).toHaveCount(0);
    expect(replacements).toBe(0);
    await sharing.getByRole("radio", { name: "Replace it with the Agenda summary" }).check();
    await expect(replace).toBeDisabled();
    await sharing.getByLabel(/I confirm replacing “Synthetic ugly sweater day”/).check();
    await audit("legacy-transition-phone");
    expect(await sharing.evaluate(element => element.scrollWidth <= element.clientWidth + 1)).toBe(true);
    await info.attach("agenda-legacy-transition-phone.png", { body: await sharing.screenshot(), contentType: "image/png" });
    await replace.evaluate((button: HTMLButtonElement) => { button.click(); button.click(); });
    await expect(sharing.getByRole("button", { name: "Pause automatic summary" })).toBeVisible();
    await expect(sharing.getByRole("heading", { name: "Current delivery" })).toHaveCount(0);
    expect(replacements).toBe(1);

    integration.canManage = false; setup.resources = []; setup.suggestedChatId = null;
    await page.getByRole("button", { name: "Refresh status" }).click();
    await page.getByText("Existing Telegram settings and jobs", { exact: true }).click();
    await expect(page.getByRole("heading", { name: "Shared read permission" })).toHaveCount(0);
    await expect(shopping).toHaveCount(0);
    await expect(documents).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Revoke my identity" })).toBeVisible();
  } finally { await page.unroute(pattern); await page.unroute(zonePath); }
}
