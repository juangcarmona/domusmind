import { useTranslation } from "react-i18next";
export type SettingsTab = "household" | "people" | "areas" | "account" | "connectedCalendars" | "about" | "telegram" | "agents" | "homes";
const tabs: { key: SettingsTab; label?: string }[] = [
  { key: "household", label: "household.title" }, { key: "people", label: "people.title" },
  { key: "areas", label: "areas.title" }, { key: "account", label: "account.title" },
  { key: "connectedCalendars", label: "connectedCalendars.tabTitle" }, { key: "homes", label: "homes.directory.settings" }, { key: "agents", label: "agents" }, { key: "telegram" }, { key: "about", label: "about.title" },
];
export function SettingsTabs({ active, onChange }: { active: SettingsTab; onChange: (tab: SettingsTab) => void }) {
  const { t } = useTranslation("settings");
  return <div className="settings-tabs" role="tablist" aria-label={t("title")} onKeyDown={event => {
    const index = tabs.findIndex(x => x.key === active);
    const next = event.key === "ArrowRight" ? (index + 1) % tabs.length : event.key === "ArrowLeft" ? (index + tabs.length - 1) % tabs.length
      : event.key === "Home" ? 0 : event.key === "End" ? tabs.length - 1 : -1;
    if (next < 0) return;
    event.preventDefault(); onChange(tabs[next].key);
    event.currentTarget.querySelectorAll<HTMLButtonElement>("[role=tab]")[next]?.focus();
  }}>
    {tabs.map(tab => <button key={tab.key} id={`settings-tab-${tab.key}`} role="tab" aria-selected={active === tab.key}
      aria-controls="settings-panel" tabIndex={active === tab.key ? 0 : -1}
      className={`settings-tab${active === tab.key ? " active" : ""}`} type="button" onClick={() => onChange(tab.key)}>
      {tab.label ? t(tab.label as never) : "Telegram"}
    </button>)}
  </div>;
}
