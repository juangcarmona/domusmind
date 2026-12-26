import { expect, test } from "@playwright/test";

test("household settings show configured family storage only to a manager", async ({ page }) => {
  const familyId = "11111111-1111-4111-8111-111111111111";
  const userId = "22222222-2222-4222-8222-222222222222";
  let isManager = true;
  let folder = "";
  await page.addInitScript(() => localStorage.setItem("dm_access_token", "synthetic-browser-test"));
  await page.route("**/api/**", async route => {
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

  await page.goto("/settings");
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
