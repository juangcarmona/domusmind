import { randomUUID } from "node:crypto";
import { expect, type Page } from "@playwright/test";

// Browser coverage uses controlled responses. PostgreSQL and the provider contract are tested independently.
export async function exerciseDocumentQuestions(page: Page) {
  const familyId = await page.evaluate(() => localStorage.getItem("dm_family_id"));
  expect(familyId).toBeTruthy();
  const documentId = randomUUID();
  const prefix = `/api/families/${familyId}/documents`;
  const document = {
    id: documentId, title: "Synthetic school timetable", provenance: "Browser test fixture",
    kind: "pdf", state: "active", updatedAtUtc: "2026-12-22T00:00:00Z", version: 1, revision: 1,
    bytes: 580, externalUrl: null, canManage: false, canRevokeTelegramSearch: false, readerIds: [],
    assetId: null, searchState: "ready", searchError: null,
  };
  const expectedAnswer = {
    status: "answered",
    quotes: [{
      documentId, title: document.title, fileRevision: 1, startPage: 1, endPage: 1,
      text: "Primary school lunch starts at 13:30.",
    }],
  };
  const pane = page.getByRole("region", { name: "Questions about documents" });
  let release: (() => void) | undefined;
  const delayed = new Promise<void>(resolve => { release = resolve; });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.route(`**${prefix}/status`, route => route.fulfill({
    json: { available: true, pdfAvailable: true, contentSearchConfigured: true, questionsConfigured: true },
  }));
  await page.route(`**${prefix}?**`, route => route.fulfill({ json: { documents: [document] } }));
  await page.route(`**${prefix}/${documentId}`, route => route.fulfill({ json: document }));
  await page.route(`**${prefix}/questions`, async route => {
    const body = route.request().postDataJSON() as { question: string; documentId?: string; fileRevision?: number };
    if (body.question === "Delayed answer") {
      expect(body.documentId).toBe(documentId);
      expect(body.fileRevision).toBe(1);
      await delayed;
      await route.fulfill({ json: {
        ...expectedAnswer, quotes: [{ ...expectedAnswer.quotes[0], text: "Stale answer must not appear." }],
      } }).catch(() => undefined);
      return;
    }
    expect(body.documentId).toBeUndefined();
    expect(body.fileRevision).toBeUndefined();
    if (body.question === "What is the gift bank account?") {
      await route.fulfill({ json: { status: "insufficient_evidence", quotes: [] } });
      return;
    }
    if (body.question === "What is for lunch today?") {
      await route.fulfill({ status: 422, json: { code: "document_question_date_required" } });
      return;
    }
    if (body.question === "Unavailable model") {
      await route.fulfill({ status: 503, json: { code: "document_question_unavailable" } });
      return;
    }
    await route.fulfill({ json: expectedAnswer });
  });

  async function ask(question: string) {
    await pane.getByRole("textbox").fill(question);
    await pane.getByRole("button", { name: "Ask", exact: true }).click();
  }

  try {
    await page.goto("/documents");
    await expect(pane).toContainText("processed locally");
    await ask("What time does primary school go to lunch?");
    await expect(pane).toContainText("13:30");
    const citation = pane.getByRole("link", { name: /^Synthetic school timetable/ });
    await expect(citation).toHaveAttribute("href", `/documents/${documentId}?revision=1&page=1`);
    await ask("What is the gift bank account?");
    await expect(pane.getByRole("status")).toContainText("enough information");
    await expect(pane).not.toContainText("13:30");
    await ask("What is for lunch today?");
    await expect(pane.getByRole("alert")).toContainText("Use a specific date");
    await ask("Unavailable model");
    await expect(pane.getByRole("alert")).toContainText("temporarily unavailable");
    await expect(pane.getByRole("link", { name: "Search within PDFs" })).toBeVisible();

    await page.getByRole("link", { name: /^Synthetic school timetable/ }).click();
    await expect(page.getByRole("button", { name: "Download PDF" })).toBeVisible();
    await pane.getByRole("checkbox", { name: /Only Synthetic school timetable/ }).check();
    const sent = page.waitForRequest(request => request.url().endsWith("/questions") &&
      request.postDataJSON().question === "Delayed answer");
    await ask("Delayed answer");
    await sent;
    await pane.getByRole("checkbox").uncheck();
    await ask("What time does primary school go to lunch?");
    await expect(pane).toContainText("13:30");
    release?.();
    await pane.getByRole("link", { name: /^Synthetic school timetable/ }).click();
    await expect(page).toHaveURL(new RegExp(`/documents/${documentId}\\?revision=1&page=1$`));
    await expect(pane).toHaveCount(0);
    await expect(page.getByText("Stale answer must not appear.")).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Download PDF" })).toBeVisible();
  } finally {
    release?.();
    await page.unroute(`**${prefix}/status`);
    await page.unroute(`**${prefix}?**`);
    await page.unroute(`**${prefix}/${documentId}`);
    await page.unroute(`**${prefix}/questions`);
  }
}
