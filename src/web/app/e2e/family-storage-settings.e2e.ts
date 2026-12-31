import { expect, test } from "@playwright/test";

test("household settings show configured family storage only to a manager", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let isManager = true;
  let folder = "";
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === `/api/families/${familyId}/documents/storage` && route.request().method() === "PUT") {
      expect(route.request().postDataJSON()).toEqual({ expectedFolder: "", folder: "archive" });
      folder = "archive";
      await route.fulfill({ status: 204 });
      return;
    }
    const responses: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "fixture@example.test" },
      "/api/families/mine": { familyId, name: "Synthetic household", primaryLanguageCode: "en" },
      [`/api/families/${familyId}/members`]: [{ memberId: userId, isCurrentUser: true, isManager }],
      [`/api/families/${familyId}/documents/status`]: {
        available: true, pdfAvailable: true, contentSearchConfigured: false,
        familyFilesPath: isManager ? ["/test/family-storage", folder].filter(Boolean).join("/") : null,
        familyFilesBasePath: isManager ? "/test/family-storage" : null,
        familyFilesFolder: isManager ? folder : null,
      },
    };
    const response = responses[path];
    await route.fulfill(response === undefined ? { status: 404 } : { json: response });
  });

  await page.goto("/family-settings?tab=storage");
  const storage = page.getByRole("region", { name: "Family storage", exact: true });
  await expect(storage.getByText("/test/family-storage", { exact: true }).first()).toBeVisible();
  await expect(storage.getByRole("status")).toHaveText("Available");
  for (const folder of ["common", "input", "output", "users"]) {
    await expect(storage.getByText(folder, { exact: true })).toBeVisible();
  }
  await storage.getByLabel("Folder on this disk").fill("archive");
  await storage.getByRole("button", { name: "Move family files" }).click();
  await expect(storage.getByText("/test/family-storage/archive", { exact: true })).toBeVisible();

  isManager = false;
  await page.reload();
  await expect(page.getByRole("heading", { name: "Household", exact: true })).toBeVisible();
  await expect(storage).toHaveCount(0);
});

test("the household name and icon update the browser and persist across sessions", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let family = { familyId, name: "Synthetic household", primaryLanguageCode: "en", iconPng: null as string | null };
  let isManager = true;
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  await page.route(url => url.pathname.startsWith("/api/"), async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === `/api/families/${familyId}/settings` && route.request().method() === "PUT") {
      const body = route.request().postDataJSON() as { name: string; iconPng?: string };
      family = { ...family, name: body.name, iconPng: body.iconPng === undefined ? family.iconPng : body.iconPng || null };
      await route.fulfill({ json: family });
      return;
    }
    const responses: Record<string, unknown> = {
      "/api/session/mode": { mode: "local-jwt" },
      "/api/setup/status": { isInitialized: true },
      "/api/auth/me": { userId, email: "fixture@example.test" },
      "/api/families/mine": family,
      [`/api/families/${familyId}/members`]: [{ memberId: userId, isCurrentUser: true, isManager }],
    };
    const response = responses[path];
    await route.fulfill(response === undefined ? { status: 404 } : { json: response });
  });

  await page.setViewportSize({ width: 393, height: 852 });
  await page.goto("/family-settings?tab=household");
  await expect(page).toHaveTitle("Synthetic household");
  const favicon = page.locator('link[rel="icon"]');
  await expect(favicon).toHaveAttribute("type", "image/png");
  const initialIcon = await favicon.getAttribute("href");
  await page.locator("#household-name").fill("Example Family");
  await page.getByLabel("Family icon").setInputFiles({
    name: "mark.png",
    mimeType: "image/png",
    buffer: Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGPwMOj5DwADzAIE00AHpgAAAABJRU5ErkJggg==", "base64"),
  });
  const settings = page.getByRole("tabpanel");
  await expect(settings.getByRole("button", { name: "Use initials" })).toBeVisible();
  await settings.getByRole("button", { name: "Save settings", exact: true }).click();
  await expect(page).toHaveTitle("Example Family");
  const saved = await favicon.getAttribute("href");
  expect(saved).toMatch(/^data:image\/png;base64,/);
  expect(saved).not.toBe(initialIcon);
  await expect(page.locator("img.brand-mark").first()).toHaveAttribute("src", saved!);

  isManager = false;
  await page.reload();
  await expect(favicon).toHaveAttribute("href", saved!);
  await expect(page.getByLabel("Family icon")).toHaveCount(0);

  isManager = true;
  await page.reload();
  await settings.getByRole("button", { name: "Use initials" }).click();
  await settings.getByRole("button", { name: "Save settings", exact: true }).click();
  await expect(favicon).not.toHaveAttribute("href", saved!);
  await expect(page.locator(".brand-mark.family-mark-initials").first()).toHaveText("EF");
});
