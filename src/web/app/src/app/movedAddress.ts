const settingsTabs: Record<string, string> = {
  household: "/family-settings?tab=household",
  people: "/family-settings?tab=people",
  telegram: "/family-settings?tab=telegram",
  homes: "/administration/connections",
  agents: "/administration/automations",
  about: "/about",
};

const suricata = "/chats/operator/suricata";

/** Where an address that was in use before the surfaces moved leads now. */
export function movedAddress(pathname: string, search: string): string | undefined {
  const path = pathname.replace(/\/+$/, "");
  if (path === "/settings") return settingsTabs[new URLSearchParams(search).get("tab") ?? ""] ?? "/account";
  if (path === "/agents/automations") return "/administration/automations";
  if (path === "/agents/operator/maintenance") return "/administration/machines";
  if (path === suricata || path.startsWith(`${suricata}/`)) return `/administration/machines/suricata${path.slice(suricata.length)}${search}`;
  return undefined;
}
