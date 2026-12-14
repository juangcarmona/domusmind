import test from "node:test";
import assert from "node:assert/strict";
import { checkTelegramCompose } from "./check-telegram-compose.mjs";
const config = () => ({ services: { domusmind: { image: `ghcr.io/juangcarmona/domusmind@sha256:${"a".repeat(64)}`,
  environment: { Telegram__Enabled: "false", Telegram__BotTokenFile: "/run/secrets/telegram_bot_token",
    Telegram__ApplicationBaseUrl: "http://node-home.fixture.invalid:24365", DOTNET_DbgEnableMiniDump: "0", COMPlus_DbgEnableMiniDump: "0" },
  volumes: [{ type: "bind", source: "/protected/synthetic-token-file", target: "/run/secrets/telegram_bot_token", read_only: true, bind: { create_host_path: false } }],
  mem_limit: 1073741824, memswap_limit: 1073741824, ulimits: { core: { soft: 0, hard: 0 } } } } });
test("staged disabled configuration is valid without granting any household authority", () => assert.equal(checkTelegramCompose(config()), true));
test("mutable image tags cannot qualify an operator rollout", () => {
  for (const tag of ["edge", "latest", "0.3.0-beta.3"]) { const c = config(); c.services.domusmind.image = `ghcr.io/juangcarmona/domusmind:${tag}`; assert.throws(() => checkTelegramCompose(c)); }
});
test("inline bot credentials and writable or auto-created mounts are rejected", () => {
  const inline = config(); inline.services.domusmind.environment.Telegram__BotToken = "synthetic-not-a-credential"; assert.throws(() => checkTelegramCompose(inline));
  for (const patch of [{ read_only: false }, { bind: { create_host_path: true } }]) { const c = config(); Object.assign(c.services.domusmind.volumes[0], patch); assert.throws(() => checkTelegramCompose(c)); }
});
test("dump capture or swap eligibility cannot qualify memory-only body keys", () => {
  const dump = config(); dump.services.domusmind.ulimits.core.hard = -1; assert.throws(() => checkTelegramCompose(dump));
  const mini = config(); mini.services.domusmind.environment.DOTNET_DbgEnableMiniDump = "1"; assert.throws(() => checkTelegramCompose(mini));
  const swap = config(); swap.services.domusmind.memswap_limit *= 2; assert.throws(() => checkTelegramCompose(swap));
});
test("application links cannot contain userinfo, query or fragment", () => {
  for (const url of ["https://name:synthetic@fixture.invalid", "https://fixture.invalid/?body=synthetic", "https://fixture.invalid/#synthetic"])
  { const c = config(); c.services.domusmind.environment.Telegram__ApplicationBaseUrl = url; assert.throws(() => checkTelegramCompose(c)); }
});

test("Compose normalization may omit explicit false and zero fields", () => {
  const c = config(); c.services.domusmind.volumes[0].bind = {}; c.services.domusmind.ulimits.core = {};
  assert.equal(checkTelegramCompose(c), true);
});
