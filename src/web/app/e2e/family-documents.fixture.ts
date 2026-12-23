import { readFile } from "node:fs/promises";
import { expect, type Page, type TestInfo } from "@playwright/test";

// Real private test API/storage, no Yaker/model/bot calls. Enable only on a disposable Documents instance.
export async function exerciseFamilyDocumentAdministration(manager: Page, member: Page, info: TestInfo) {
  const pdf = await readFile(new URL("../../../../docs/product/changes/active/chg-household-documents/drafts/design/surfaces/menu-enero-sintetico.pdf", import.meta.url));
  const title = "Family menu for document administration";
  for (const page of [manager, member]) await page.setViewportSize({ width: 393, height: 852 });
  await member.goto("/documents");
  await member.getByRole("button", { name: "Add document", exact: true }).click();
  await expect(member.getByLabel("Document audience")).toHaveValue("family");
  await expect(member.locator('input[name="allowContentSearch"]')).toHaveCount(0);
  await member.getByLabel("Title", { exact: true }).fill(title);
  await member.getByLabel("Source").fill("School fixture");
  await member.locator('input[name="pdf"]').setInputFiles({ name: "menu.pdf", mimeType: "application/pdf", buffer: pdf });
  const stored = member.waitForResponse(response => response.url().endsWith("/documents/pdf") && response.request().method() === "POST");
  await member.getByRole("button", { name: "Save document", exact: true }).click();
  const upload = await stored;
  expect(upload.status()).toBe(201);
  const document = await upload.json() as { id: string; isFamilyDocument: boolean; shareWithWholeFamily: boolean; searchState: string; canManage: boolean };
  expect(document).toMatchObject({ isFamilyDocument: true, shareWithWholeFamily: true, searchState: "pending", canManage: false });
  await expect(member.getByRole("heading", { name: title, exact: true })).toBeVisible();
  await expect(member.getByRole("button", { name: "Delete", exact: true })).toHaveCount(0);

  await manager.goto(`/documents/${document.id}`);
  await expect(manager.getByRole("heading", { name: title, exact: true })).toBeVisible();
  const familyBox = manager.getByRole("checkbox", { name: "Everyone in the family, including new members", exact: true });
  await expect(familyBox).toBeChecked();
  await familyBox.uncheck();
  await manager.getByRole("checkbox", { name: "E2E Manager", exact: true }).check();
  const restriction = manager.waitForResponse(response => response.url().endsWith("/readers") && response.request().method() === "PUT");
  await manager.getByRole("button", { name: "Save permissions", exact: true }).click();
  expect((await restriction).status()).toBe(200);
  await member.reload();
  await expect(member.getByRole("alert")).toContainText("unavailable to your account");
  await expect(manager.getByRole("button", { name: "Delete", exact: true })).toBeVisible();
  manager.once("dialog", dialog => void dialog.accept());
  const removed = manager.waitForResponse(response => response.request().method() === "DELETE" && response.url().includes(document.id));
  await manager.getByRole("button", { name: "Delete", exact: true }).click();
  expect((await removed).status()).toBe(200);
  await expect(manager).toHaveURL(/\/documents$/);
  await expect(manager.getByRole("link", { name: title, exact: false })).toHaveCount(0);
  expect(await manager.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  await info.attach("family-document-deleted-phone.png", { body: await manager.screenshot(), contentType: "image/png" });
}
