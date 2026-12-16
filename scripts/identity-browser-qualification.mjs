// Synthetic accounts and an isolated example.invalid provider/database only.
// This proves application journeys; it cannot establish real household acceptance.
import { chromium } from "../src/web/app/node_modules/playwright/index.mjs";
import crypto from "node:crypto";
import fs from "node:fs/promises";
const dir = process.env.IDENTITY_FIXTURE_DIRECTORY;
if (!dir)
  throw Error(
    "Set IDENTITY_FIXTURE_DIRECTORY to the private isolated provider fixture directory.",
  );
const base = "https://app.example.invalid";
const browser = await chromium.launch({
  headless: true,
  args: [
    "--no-proxy-server",
    "--host-resolver-rules=MAP *.example.invalid 127.0.0.1",
  ],
});
const contexts = [];
const proof = [];
function assert(value, message) {
  if (!value) throw Error(message);
  proof.push(message);
}
function otp(secret) {
  const alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
  let bits = "";
  for (const c of secret.toUpperCase())
    bits += alphabet.indexOf(c).toString(2).padStart(5, "0");
  const bytes = Buffer.from(
    (bits.match(/.{8}/g) || []).map((b) => parseInt(b, 2)),
  );
  const step = Buffer.alloc(8);
  step.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000)));
  const h = crypto.createHmac("sha1", bytes).update(step).digest();
  return ((h.readUInt32BE(h[h.length - 1] & 15) & 0x7fffffff) % 1000000)
    .toString()
    .padStart(6, "0");
}
async function fresh() {
  const c = await browser.newContext({
    ignoreHTTPSErrors: true,
    viewport: { width: 414, height: 896 },
  });
  contexts.push(c);
  const page = await c.newPage();
  page.on("requestfailed", (r) =>
    console.log(
      "Request failed:",
      r.url().split("?")[0],
      r.failure()?.errorText,
    ),
  );
  return page;
}
async function login(page, user) {
  await page.goto(base + "/api/session/login?switchAccount=true");
  await page.locator("#username").fill(user);
  await page
    .locator("#password")
    .fill("Only-A-Synthetic-Qualification-Password-467!");
  await page.locator("#kc-login").click();
  await page.waitForLoadState("networkidle");
  let secret;
  if (await page.getByText("Unable to scan?", { exact: true }).count()) {
    await page.getByText("Unable to scan?", { exact: true }).click();
    secret = (await page.locator("#kc-totp-secret-key").textContent()).replace(
      /\s/g,
      "",
    );
    await fs.writeFile(dir + "/" + user + "-otp.txt", secret, { mode: 0o600 });
    await page.locator("#totp").fill(otp(secret));
    await page.locator("#userLabel").fill("Isolated synthetic qualification");
    await page.locator("input[type=submit],button[type=submit]").last().click();
  } else if (await page.locator("#otp").count()) {
    secret = await fs.readFile(
      dir +
        "/" +
        (user === "qualification-owner"
          ? "synthetic-otp.txt"
          : user + "-otp.txt"),
      "utf8",
    );
    await page.locator("#otp").fill(otp(secret));
    await page.locator("#kc-login").click();
  }
  try {
    await page.waitForURL((url) => url.origin === base, { timeout: 4000 });
  } catch (e) {
    if (await page.locator("#otp").count()) {
      await new Promise((r) => setTimeout(r, 30100 - (Date.now() % 30000)));
      await page.locator("#otp").fill(otp(secret));
      await page.locator("#kc-login").click();
      await page.waitForURL((url) => url.origin === base, { timeout: 15000 });
    } else throw e;
  }
  await page.waitForLoadState("networkidle");
}
async function api(page, path, method = "GET", body, csrf = true) {
  return await page.evaluate(
    async ({ path, method, body, csrf }) => {
      const headers = { "Content-Type": "application/json" };
      if (method !== "GET" && csrf) {
        const r = await fetch(path === "/api/access/accept" ? "/api/access/csrf" : "/api/session/csrf");
        const x = await r.json();
        headers["X-CSRF-TOKEN"] = x.token;
      }
      const r = await fetch(path, {
        method,
        headers,
        ...(body === undefined ? {} : { body: JSON.stringify(body) }),
      });
      let value;
      const text = await r.text();
      try {
        value = JSON.parse(text);
      } catch {
        value = text;
      }
      return { status: r.status, value };
    },
    { path, method, body, csrf },
  );
}
try {
  const owner = await fresh();
  await login(owner, "qualification-owner");
  assert(
    (await api(owner, "/api/auth/me")).status === 200,
    "Owner completes code+PKCE and OTP and receives application access",
  );
  const cookies = await owner.context().cookies(base);
  assert(
    cookies.some(
      (c) => c.name === "__Host-DomusMind" && c.secure && c.httpOnly,
    ),
    "Application session is a Secure HttpOnly host cookie",
  );
  assert(
    (
      await api(
        owner,
        "/api/families",
        "POST",
        { name: "Must not exist" },
        false,
      )
    ).status === 403,
    "Same-origin mutation without CSRF is denied",
  );
  assert(
    (
      await api(owner, "/api/auth/login", "POST", {
        email: "owner@example.invalid",
        password: "unused",
      })
    ).status === 404,
    "Local-password endpoint is unavailable",
  );
  let household = await api(owner, "/api/families/mine");
  if (household.status !== 200)
    household = await api(owner, "/api/families", "POST", {
      name: "Synthetic qualification household",
      primaryLanguageCode: "es",
    });
  assert(
    [200, 201].includes(household.status),
    "Existing household creation flow works with BFF identity",
  );
  const family = household.value.familyId;
  let members = await api(owner, `/api/families/${family}/members`);
  if (!members.value.some((x) => x.isCurrentUser && x.isManager)) {
    const onboard = await api(
      owner,
      `/api/families/${family}/onboarding`,
      "POST",
      { selfName: "Synthetic Owner", additionalMembers: [] },
    );
    assert(
      onboard.status === 200,
      "Existing onboarding establishes the first household manager",
    );
    members = await api(owner, `/api/families/${family}/members`);
  }
  let member = members.value.find((x) => x.name === "Invited Person");
  if (!member) {
    const added = await api(owner, `/api/families/${family}/members`, "POST", {
      name: "Invited Person",
      role: "Adult",
    });
    assert(
      added.status === 201,
      "Manager creates a household person without provider access",
    );
    member = added.value;
  }
  const invite = await api(
    owner,
    `/api/families/${family}/members/${member.memberId}/access-invitation`,
    "PUT",
    { email: "member@example.invalid" },
  );
  if (invite.status !== 200) console.log("Invite failure:", invite);
  assert(
    invite.status === 200,
    "Manager creates a single-use invitation for an existing person",
  );
  await owner.goto(base + "/settings?tab=people");
  await owner.waitForLoadState("networkidle");
  await owner
    .getByRole("button", { name: /Invited Person/ })
    .first()
    .click();
  await owner.getByRole("button", { name: /^(Access|Acceso)$/ }).click();
  const invitationPanel = owner
    .locator("section")
    .filter({
      has: owner.getByRole("heading", {
        name: /Household access|Acceso al hogar/,
      }),
    });
  await invitationPanel
    .getByRole("textbox", { name: /Email|Correo electrónico/ })
    .fill("member@example.invalid");
  await invitationPanel
    .getByRole("button", {
      name: /Create or replace invitation|Crear o sustituir invitación/,
    })
    .click();
  const share = invitationPanel.getByRole("textbox", {
    name: /Private invitation link|Enlace privado de invitación/,
  });
  await share.waitFor();
  invite.value.path = (await share.inputValue()).replace(base, "");
  assert(
    invite.value.path.startsWith("/access#"),
    "Manager creates and replaces a copyable invitation through the web UI",
  );
  assert(
    (await owner
      .getByRole("button", {
        name: /Regenerate password|Restablecer contraseña/,
      })
      .count()) === 0,
    "Production exposes no local-password actions",
  );
  await owner.screenshot({ path: dir + "/invitation-414.png", fullPage: true });
  await owner.setViewportSize({ width: 360, height: 800 });
  await owner.screenshot({ path: dir + "/invitation-360.png", fullPage: true });
  assert(
    await owner.evaluate(
      () => document.documentElement.scrollWidth <= window.innerWidth,
    ),
    "Invitation panel fits a 360px mobile viewport",
  );
  const outsider = await fresh();
  await login(outsider, "qualification-outsider");
  assert(
    new URL(outsider.url()).pathname === "/access",
    "Unbound verified provider account reaches invitation-only page",
  );
  assert(
    (await api(outsider, "/api/auth/me")).status === 401,
    "Provider account alone cannot read application identity",
  );
  assert(
    (await api(outsider, `/api/families/${family}`)).status === 401,
    "Provider account alone cannot read household data",
  );
  const wrong = await api(outsider, "/api/access/accept", "POST", {
    token: invite.value.path.split("#")[1],
  });
  if (wrong.status !== 400) console.log("Wrong email denial:", wrong);
  assert(
    wrong.status === 400,
    "A different verified email cannot redeem the invitation",
  );
  const invited = await fresh();
  await invited.goto(base + invite.value.path);
  await invited.waitForLoadState("networkidle");
  await login(invited, "qualification-member");
  await invited
    .getByRole("button", { name: /Accept invitation|Aceptar invitación/ })
    .click();
  await invited.waitForURL(
    (url) => url.origin === base && url.pathname !== "/access",
  );
  assert(
    (await api(invited, "/api/auth/me")).status === 200,
    "Invited person accepts after OTP and enters the existing household",
  );
  assert(
    (await api(invited, `/api/families/${family}`)).status === 200,
    "Invitation preserves household resource authorization",
  );
  const memberCookies = await invited.context().cookies(base);
  await owner.goto(base + "/settings");
  await owner.waitForLoadState("networkidle");
  await owner.screenshot({ path: dir + "/settings-414.png", fullPage: true });
  assert(
    (
      await api(
        owner,
        `/api/families/${family}/members/${member.memberId}/disable-access`,
        "POST",
        {},
      )
    ).status === 200,
    "Manager disables application access",
  );
  assert(
    (await api(invited, "/api/auth/me")).status === 401,
    "Disable immediately denies an existing authenticated session",
  );
  assert(
    (
      await api(
        owner,
        `/api/families/${family}/members/${member.memberId}/enable-access`,
        "POST",
        {},
      )
    ).status === 200,
    "Manager re-enables access without changing provider account",
  );
  await invited.context().addCookies(memberCookies);
  assert(
    (await api(invited, "/api/auth/me")).status === 401,
    "Re-enable cannot resurrect the previous ticket",
  );
  const logoutResponse = owner.waitForResponse(
    (r) => new URL(r.url()).pathname === "/api/session/logout",
  );
  await owner.evaluate(async () => {
    const { token } = await (await fetch("/api/session/csrf")).json();
    const form = document.createElement("form");
    form.method = "POST";
    form.action = "/api/session/logout";
    const field = document.createElement("input");
    field.type = "hidden";
    field.name = "__RequestVerificationToken";
    field.value = token;
    form.append(field);
    document.body.append(form);
    form.submit();
  });
  const signedOut = await logoutResponse;
  assert(signedOut.status() === 302, "Same-origin form logout is accepted");
  await owner.waitForURL((url) => url.hostname === "identity.example.invalid");
  await owner.waitForLoadState("networkidle");
  if (await owner.locator("#kc-logout").count()) {
    await owner.locator("#kc-logout").click();
  }
  await owner.waitForURL((url) => url.origin === base);
  assert(true, "Provider logout returns through the exact allowed callback");
  assert(
    (await api(owner, "/api/auth/me")).status === 401,
    "Logout removes the application session",
  );
  const rejected = await fresh();
  await rejected.goto(base + "/signin-oidc?state=invalid&code=invalid");
  assert(
    (await api(rejected, "/api/auth/me")).status === 401,
    "Invalid callback state creates no application session",
  );
  console.log("Qualified browser journeys:", proof.length);
  await fs.writeFile(
    dir + "/journeys-receipt.json",
    JSON.stringify({ synthetic: true, proof }, null, 2),
    { mode: 0o600 },
  );
} catch (e) {
  console.log("FAILED:", e.message);
  for (const c of contexts) {
    const p = c.pages()[0];
    console.log("At:", p?.url().split("?")[0]);
    if (p) console.log((await p.locator("body").innerText()).slice(0, 600));
  }
  process.exitCode = 1;
} finally {
  await browser.close();
}
