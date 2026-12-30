import { expect, test } from "@playwright/test";

const original = { state: "ready", text: "Horario del comedor de diciembre de 2026.", source: "automatic", fileRevision: 1, version: 2, generatedAtUtc: "2026-12-22T00:00:00Z" };
const route = "**/api/families/*/documents/*/synopsis";
const fixture = "/e2e/fixtures/document-synopsis.html";

test("manager edits a revision-bound description on a phone", async ({ page }) => {
  await page.setViewportSize({ width: 393, height: 852 });
  let value = { ...original };
  await page.route(route, async request => {
    if (request.request().method() === "PUT") {
      expect(request.request().postDataJSON()).toEqual({ fileRevision: 1, expectedDocumentVersion: 3, expectedSynopsisVersion: 2, text: "Horario corregido por la familia." });
      value = { ...value, text: "Horario corregido por la familia.", source: "manual", version: 3 };
    }
    await request.fulfill({ json: value });
  });
  await page.goto(fixture);
  await expect(page.getByText(original.text)).toBeVisible();
  await page.getByRole("button", { name: "Editar descripción" }).click();
  await page.getByRole("textbox").fill("Horario corregido por la familia.");
  await page.getByRole("button", { name: "Guardar descripción" }).click();
  await expect(page.getByText("Descripción editada", { exact: true })).toBeVisible();
  await expect(page.getByText("Horario corregido por la familia.")).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
});

test("a reader sees the description without editing controls", async ({ page }) => {
  await page.route(route, request => request.fulfill({ json: original }));
  await page.goto(`${fixture}?manager=false`);
  await expect(page.getByText(original.text)).toBeVisible();
  await expect(page.getByRole("button", { name: "Editar descripción" })).toHaveCount(0);
});

test("a conflicting edit retains the draft and reports the conflict", async ({ page }) => {
  await page.route(route, request => request.request().method() === "PUT"
    ? request.fulfill({ status: 409, json: { code: "document_synopsis_changed" } })
    : request.fulfill({ json: original }));
  await page.goto(fixture);
  await page.getByRole("button", { name: "Editar descripción" }).click();
  await page.getByRole("textbox").fill("Una corrección pendiente.");
  await page.getByRole("button", { name: "Guardar descripción" }).click();
  await expect(page.getByRole("alert")).toBeVisible();
  await expect(page.getByRole("textbox")).toHaveValue("Una corrección pendiente.");
});

test("a stale revision never displays its old description", async ({ page }) => {
  await page.route(route, request => request.fulfill({ json: { ...original, fileRevision: 2 } }));
  await page.goto(fixture);
  await expect(page.getByRole("alert")).toBeVisible();
  await expect(page.getByText(original.text)).toHaveCount(0);
});


for (const [device, viewport] of [
  ["desktop", { width: 1440, height: 900 }],
  ["phone", { width: 393, height: 852 }],
] as const) {
  test(`a reader sees which PDF pages could not be read on a ${device}`, async ({ page }, testInfo) => {
    await page.setViewportSize(viewport);
    let read = 0;
    await page.route("**/api/families/*/documents/*/index", request => request.fulfill({
      json: ++read === 1 ? { state: "reading", fileRevision: 1 } : { state: "partial", fileRevision: 1, missingPages: [2, 4] },
    }));
    await page.goto(`${fixture}?readiness`);
    await expect(page.getByRole("status")).toHaveText("DomusMind está leyendo esta versión.");
    await expect(page.getByRole("status")).toHaveText("DomusMind solo pudo leer parte de esta versión. Páginas sin texto extraíble: 2, 4.");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await testInfo.attach(`document-readiness-${device}`, { body: await page.screenshot(), contentType: "image/png" });
  });
}
