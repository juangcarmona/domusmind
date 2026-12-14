import { readFileSync } from "node:fs";
import { pathToFileURL } from "node:url";

// Consume resolved Compose JSON via stdin. Never print its credential-bearing content.
export class TelegramComposeError extends Error {}
export function checkTelegramCompose(config) {
  const app = config.services?.domusmind;
  if (!app || !/^ghcr\.io\/juangcarmona\/domusmind@sha256:[a-f0-9]{64}$/.test(app.image ?? ""))
    throw new TelegramComposeError("An exact reviewed DomusMind image digest is required.");
  const env = app.environment ?? {};
  if (!["true", "false"].includes(String(env.Telegram__Enabled))) throw new TelegramComposeError("Telegram activation must be explicit.");
  if (Object.keys(env).some(key => /telegram/i.test(key) && /token/i.test(key) && key !== "Telegram__BotTokenFile"))
    throw new TelegramComposeError("A bot credential must not be supplied through environment values.");
  if (env.Telegram__BotTokenFile !== "/run/secrets/telegram_bot_token") throw new TelegramComposeError("The protected token file mount is required.");
  let url;
  try { url = new URL(env.Telegram__ApplicationBaseUrl); } catch { throw new TelegramComposeError("A reachable application base URL is required."); }
  if (!["http:", "https:"].includes(url.protocol) || url.username || url.password || url.search || url.hash)
    throw new TelegramComposeError("The application base URL cannot carry credentials, query or fragment.");
  const mount = app.volumes?.find(v => v.target === env.Telegram__BotTokenFile);
  if (mount?.type !== "bind" || mount.read_only !== true || !mount.bind || mount.bind.create_host_path === true)
    throw new TelegramComposeError("The existing protected token file must be bound read-only without automatic creation.");
  const core = app.ulimits?.core;
  if (!(core === 0 || core && (core.soft ?? 0) === 0 && (core.hard ?? 0) === 0)
      || String(env.DOTNET_DbgEnableMiniDump) !== "0" || String(env.COMPlus_DbgEnableMiniDump) !== "0")
    throw new TelegramComposeError("Core dumps and .NET automatic minidumps must be disabled.");
  if (!(Number(app.mem_limit) > 0) || Number(app.memswap_limit) !== Number(app.mem_limit))
    throw new TelegramComposeError("A bounded RAM limit and equal RAM-plus-swap limit are required.");
  return true;
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try { checkTelegramCompose(JSON.parse(readFileSync(0, "utf8"))); process.stdout.write("Telegram Compose boundaries are valid.\n"); }
  catch (error) { process.stderr.write(error instanceof TelegramComposeError ? `${error.message}\n` : "Cannot validate resolved Compose JSON.\n"); process.exitCode = 1; }
}
