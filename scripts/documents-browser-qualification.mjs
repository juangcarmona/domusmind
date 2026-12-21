import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { randomUUID } from "node:crypto";
import { chromium, devices } from "../src/web/app/node_modules/playwright/index.mjs";

const base = new URL(process.env.DOCUMENTS_PILOT_ORIGIN ?? "http://127.0.0.1:5325");
assert(["127.0.0.1", "localhost"].includes(base.hostname), "Use an isolated local DomusMind instance.");
const owner = credentials("DOCUMENTS_OWNER");
const reader = credentials("DOCUMENTS_READER");
assert.notEqual(owner[0], reader[0], "Use independent synthetic household accounts.");

const menuUrl = new URL("../docs/product/changes/active/chg-household-documents/drafts/design/surfaces/menu-enero-sintetico.pdf", import.meta.url);
const menu = await readFile(menuUrl);
const qualifyContent = process.env.DOCUMENTS_CONTENT_PILOT === "1";
const salt = randomUUID().slice(0, 6);
const menuTitle = `Menú del colegio ${salt}`;
const contractTitle = `Contrato de alquiler ${salt}`;
const invoiceTitle = `Factura de luz ${salt}`;
const linkTitle = `Portal del colegio ${salt}`;
const externalUrl = "https://provider.example.invalid/menu";
const browser = await chromium.launch({ executablePath: process.env.DOCUMENTS_TEST_CHROMIUM });
const contexts = [];
try {
  const uploader = await signIn(owner);
  let externalRequests = 0;
  uploader.on("request", request => {
    if (new URL(request.url()).hostname === "provider.example.invalid") externalRequests++;
  });
  await uploader.getByRole("button", { name: "Open navigation" }).click();
  await uploader.getByRole("navigation", { name: "Mobile navigation" }).getByRole("link", { name: "Documentos" }).click();
  await uploader.getByRole("heading", { name: "Documentos", exact: true }).waitFor();
  assert(await uploader.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth));

  const menuPath = await upload(uploader, menuTitle, "Colegio de prueba", menu, "../../menu.pdf");
  assert.deepEqual(await download(uploader), menu);
  await uploader.getByRole("link", { name: "Volver a Documentos" }).click();
  await uploader.getByRole("searchbox", { name: "Buscar por título" }).fill(menuTitle);
  const titleSearch = uploader.waitForResponse(response => new URL(response.url()).searchParams.get("title") === menuTitle);
  await uploader.getByRole("button", { name: "Buscar", exact: true }).click();
  assert.equal((await titleSearch).status(), 200);
  const result = await uploader.getByRole("link", { name: menuTitle, exact: false }).getAttribute("href");
  assert.equal(result, menuPath);
  await uploader.waitForFunction(() => document.querySelectorAll(".documents-list li").length === 1);
  console.log("mobile menu upload, attachment bytes, title search, layout");

  await upload(uploader, contractTitle, "Arrendador ficticio", makePdf("Contrato sintetico"), "contrato.pdf");
  await uploader.getByRole("link", { name: "Volver a Documentos" }).click();
  const invoice = makePdf("Factura sintetica");
  await upload(uploader, invoiceTitle, "Comercializadora ficticia", invoice, "factura.pdf");
  assert.deepEqual(await download(uploader), invoice);
  await uploader.getByRole("link", { name: "Volver a Documentos" }).click();
  await uploader.getByRole("button", { name: "Añadir documento" }).click();
  await uploader.getByLabel("Tipo").selectOption("external");
  await uploader.getByLabel("Título", { exact: true }).fill(linkTitle);
  await uploader.getByLabel("Procedencia").fill("Portal ficticio del colegio");
  await uploader.locator('input[name="url"]').fill(externalUrl);
  await uploader.getByRole("button", { name: "Guardar documento" }).click();
  await uploader.getByRole("heading", { name: linkTitle }).waitFor();
  assert.equal(await uploader.getByRole("link", { name: "Abrir enlace externo" }).getAttribute("href"), externalUrl);
  assert.equal(externalRequests, 0);
  console.log("synthetic lease, invoice and external reference with no client request");

  const viewer = await signIn(reader);
  await viewer.goto(new URL(menuPath, base).href);
  await viewer.getByRole("alert").getByText("Este documento no está disponible para tu cuenta.").waitFor();
  await uploader.goto(new URL(menuPath, base).href);
  await uploader.getByRole("heading", { name: menuTitle }).waitFor();
  if (qualifyContent) {
    await activateIndex(uploader);
    await findMenuContent(viewer, "text");
    await viewer.getByText("No se encontraron pasajes en los documentos disponibles para ti.").waitFor();
    await viewer.goto(new URL(menuPath, base).href);
  }
  const memberBox = uploader.getByRole("checkbox", { name: process.env.DOCUMENTS_READER_DISPLAY ?? "Bruno sintético" });
  await memberBox.check();
  const grant = uploader.waitForResponse(response => response.url().endsWith("/readers"));
  await uploader.getByRole("button", { name: "Guardar permisos" }).click();
  assert.equal((await grant).status(), 200);
  await viewer.reload();
  await viewer.getByRole("heading", { name: menuTitle }).waitFor();
  assert.deepEqual(await download(viewer), menu);
  assert.equal(await viewer.getByRole("button", { name: "Guardar permisos" }).count(), 0);

  let citedUrl;
  if (qualifyContent) {
    for (const mode of ["text", "semantic"]) {
      await findMenuContent(viewer, mode);
      const citation = viewer.locator("article").filter({ has: viewer.getByRole("heading", { name: menuTitle, exact: true }) });
      await citation.getByText("Páginas 1–1 · versión 1").waitFor();
      await citation.getByText(/lentejas/i).waitFor();
      await citation.getByRole("link", { name: "Ver documento citado" }).click();
      await viewer.getByText("Cita de la página 1 · versión 1").waitFor();
      assert.deepEqual(await download(viewer), menu);
      citedUrl = viewer.url();
    }
    await viewer.goto(new URL(menuPath, base).href);
    console.log("restricted lexical and semantic PDF results, cited page, original bytes and initial denial");
  }

  const revised = makePdf("Menu escolar revisado");
  await uploader.locator('input[type="file"]').setInputFiles({ name: "revisado.pdf", mimeType: "application/pdf", buffer: revised });
  const putPdf = uploader.waitForResponse(response => response.url().endsWith("/pdf") && response.request().method() === "PUT");
  await uploader.getByRole("button", { name: "Guardar nueva versión" }).click();
  assert.equal((await putPdf).status(), 200);
  assert.deepEqual(await download(viewer), revised);
  if (qualifyContent) {
    await viewer.goto(citedUrl);
    await viewer.getByRole("alert").getByText(/cita corresponde a una versión anterior/i).waitFor();
    assert.equal(await viewer.getByRole("button", { name: "Descargar PDF" }).count(), 0);
    await viewer.goto(new URL(menuPath, base).href);
    await uploader.goto(new URL(menuPath, base).href);
    const [withdraw] = await Promise.all([
      uploader.waitForResponse(response => response.url().endsWith("/index") && response.request().method() === "POST"),
      uploader.getByRole("button", { name: "Retirar de la búsqueda de contenido" }).click(),
    ]);
    assert.equal(withdraw.status(), 200);
    assert.equal((await withdraw.json()).state, "disabled");
    console.log("stale citation cannot open replacement bytes, remote withdrawal confirmed");
  }
  const grantChange = uploader.waitForResponse(response => response.url().endsWith("/readers") && response.ok());
  await memberBox.uncheck();
  await uploader.getByRole("button", { name: "Guardar permisos" }).click();
  await grantChange;
  await viewer.getByRole("button", { name: "Descargar PDF" }).click();
  await viewer.getByRole("alert").getByText("Este documento no está disponible para tu cuenta.").waitFor();
  await viewer.reload();
  await viewer.getByRole("alert").getByText("Este documento no está disponible para tu cuenta.").waitFor();
  console.log("reader denied, granted, downloaded revised original, revoked while page stayed open");
} finally {
  for (const context of contexts) await context.close();
  await browser.close();
}

function credentials(prefix) {
  const email = process.env[`${prefix}_EMAIL`];
  const password = process.env[`${prefix}_PASSWORD`];
  assert(email?.endsWith("@example.invalid") && password, `Provide ${prefix}_EMAIL and PASSWORD for synthetic accounts.`);
  return [email, password];
}

async function signIn([email, password]) {
  const context = await browser.newContext({ ...devices["iPhone 13"], locale: "es-ES", acceptDownloads: true });
  contexts.push(context);
  const page = await context.newPage();
  page.setDefaultTimeout(7500);
  await page.goto(base.href);
  await page.locator("#email").fill(email);
  await page.locator("#password").fill(password);
  await page.locator(".auth-submit").click();
  await page.getByRole("button", { name: "Open navigation" }).waitFor();
  return page;
}

async function upload(page, title, source, bytes, originalName) {
  await page.getByRole("button", { name: "Añadir documento" }).click();
  await page.getByLabel("Título", { exact: true }).fill(title);
  await page.getByLabel("Procedencia").fill(source);
  await page.locator('input[type="file"]').setInputFiles({ name: originalName, mimeType: "application/pdf", buffer: bytes });
  await page.getByRole("button", { name: "Guardar documento" }).click();
  await page.getByRole("heading", { name: title }).waitFor();
  return new URL(page.url()).pathname;
}

async function activateIndex(page) {
  let button = page.getByRole("button", { name: "Activar búsqueda de contenido" });
  for (let attempt = 0; attempt < 8; attempt++) {
    const reply = page.waitForResponse(response => response.url().endsWith("/index") && response.request().method() === "POST");
    await button.click();
    const response = await reply;
    assert.equal(response.status(), 200);
    const { state } = await response.json();
    if (state === "ready") {
      await page.getByText("El contenido de esta versión aparece en la búsqueda.").waitFor();
      return;
    }
    assert.equal(state, "pending");
    button = page.getByRole("button", { name: "Comprobar la publicación" });
  }
  assert.fail("Index did not become ready.");
}

async function findMenuContent(page, mode) {
  await page.goto(new URL("/documents/search", base).href);
  await page.getByRole("searchbox", { name: "¿Qué buscas en los documentos?" }).fill("lentejas");
  await page.getByRole("combobox", { name: "Modo" }).selectOption(mode);
  const completed = page.waitForResponse(response => response.url().endsWith("/search/content") && response.request().method() === "POST");
  await page.getByRole("button", { name: "Buscar", exact: true }).click();
  assert.equal((await completed).status(), 200);
}

async function download(page) {
  const downloaded = page.waitForEvent("download");
  await page.getByRole("button", { name: "Descargar PDF" }).click();
  return readFile(await (await downloaded).path());
}

function makePdf(text) {
  const content = `BT /F1 14 Tf 50 780 Td (${text}) Tj ET\n`;
  const objects = [
    "<< /Type /Catalog /Pages 2 0 R >>",
    "<< /Type /Pages /Count 1 /Kids [3 0 R] >>",
    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
    `<< /Length ${content.length} >>\nstream\n${content}endstream`,
    "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
  ];
  let pdf = "%PDF-1.4\n";
  const offsets = objects.map((object, index) => {
    const offset = pdf.length;
    pdf += `${index + 1} 0 obj\n${object}\nendobj\n`;
    return offset;
  });
  const index = pdf.length;
  pdf += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n`;
  for (const offset of offsets) pdf += `${String(offset).padStart(10, "0")} 00000 n \n`;
  return Buffer.from(`${pdf}trailer\n<< /Size ${objects.length + 1} /Root 1 0 R >>\nstartxref\n${index}\n%%EOF\n`);
}
