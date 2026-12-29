import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { expect, type APIRequestContext, type Page } from "@playwright/test";

// Setup happens once in a database. The onboarding journey does it through the screens and leaves its account here,
// so that the other journeys can sign in and work with their own data. Alone, a journey sets up the household itself.
const ACCOUNT = join(tmpdir(), "domusmind-e2e-account.json");

interface Account { email: string; password: string }

export function saveAccount(account: Account) {
  writeFileSync(ACCOUNT, JSON.stringify(account));
}

export interface HouseholdSession {
  familyId: string;
  memberId: string;
  send: <T>(method: "GET" | "POST" | "PUT" | "PATCH" | "DELETE", path: string, data?: unknown) => Promise<T>;
}

async function signIn(request: APIRequestContext, account: Account): Promise<string | null> {
  const response = await request.post("/api/auth/login", { data: account });
  return response.ok() ? (await response.json() as { accessToken: string }).accessToken : null;
}

async function setUp(request: APIRequestContext): Promise<string> {
  const status = await (await request.get("/api/setup/status")).json() as { isInitialized: boolean };
  if (status.isInitialized)
    throw new Error("This database already has a household and its account is unknown. Run household-onboarding first, or use an empty database.");
  const account = { email: "journeys@example.test", password: "Synthetic-Passw0rd!" };
  expect((await request.post("/api/setup/initialize", { data: account })).status()).toBe(201);
  const token = (await signIn(request, account))!;
  const headers = { Authorization: `Bearer ${token}` };
  const family = await request.post("/api/families", { headers, data: { name: "Journeys household", primaryLanguageCode: "en" } });
  expect(family.ok(), await family.text()).toBeTruthy();
  const { familyId } = await family.json() as { familyId: string };
  const onboarding = await request.post(`/api/families/${familyId}/onboarding`, { headers, data: { selfName: "Juan" } });
  expect(onboarding.ok(), await onboarding.text()).toBeTruthy();
  saveAccount(account);
  return token;
}

/** Signs the page in as the manager of the household and returns its API, to prepare what a journey starts from. */
export async function openHousehold(page: Page): Promise<HouseholdSession> {
  const known = existsSync(ACCOUNT) ? await signIn(page.request, JSON.parse(readFileSync(ACCOUNT, "utf8")) as Account) : null;
  const token = known ?? await setUp(page.request);
  await page.addInitScript((value) => localStorage.setItem("dm_access_token", value), token);
  const send = async <T>(method: string, path: string, data?: unknown): Promise<T> => {
    const response = await page.request.fetch(path, { method, data, headers: { Authorization: `Bearer ${token}` } });
    expect(response.ok(), `${method} ${path}: ${response.status()} ${await response.text()}`).toBeTruthy();
    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
  };
  const { familyId } = await send<{ familyId: string }>("GET", "/api/families/mine");
  const members = await send<Array<{ memberId: string; isCurrentUser: boolean }>>("GET", `/api/families/${familyId}/members`);
  return { familyId, memberId: members.find((member) => member.isCurrentUser)!.memberId, send };
}

/** Signs another page in as a person of the household with an account of their own. */
export async function signInAs(page: Page, home: HouseholdSession, memberId: string) {
  const email = `${memberId}@example.test`;
  const { temporaryPassword } = await home.send<{ temporaryPassword: string }>(
    "POST", `/api/families/${home.familyId}/members/${memberId}/provision-access`, { email });
  const first = await signIn(page.request, { email, password: temporaryPassword });
  const password = "Synthetic-Passw0rd!";
  const changed = await page.request.post("/api/auth/change-password",
    { headers: { Authorization: `Bearer ${first}` }, data: { currentPassword: temporaryPassword, newPassword: password } });
  expect(changed.ok(), await changed.text()).toBeTruthy();
  const token = (await signIn(page.request, { email, password }))!;
  await page.addInitScript((value) => localStorage.setItem("dm_access_token", value), token);
}
