import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";

export type SettingsSection = { key: string; label: string; content: React.ReactNode };

/** A settings page whose open section is in the address, as ?tab=. */
export function SettingsTabs({ title, sections, initial }: { title: string; sections: readonly SettingsSection[]; initial?: string }) {
  const [params, setParams] = useSearchParams();
  const requested = params.get("tab") ?? initial;
  const active = sections.find(section => section.key === requested) ?? sections[0];

  function open(key: string) {
    setParams(current => {
      const next = new URLSearchParams(current);
      next.set("tab", key);
      return next;
    });
  }

  useEffect(() => {
    document.getElementById(`settings-tab-${active.key}`)?.scrollIntoView?.({ block: "nearest", inline: "nearest" });
  }, [active.key]);

  return <div className="page-wrap settings-page">
    <h1 className="page-title">{title}</h1>
    <div className="settings-tabs" role="tablist" aria-label={title} onKeyDown={event => {
      const index = sections.indexOf(active);
      const next = event.key === "ArrowRight" ? (index + 1) % sections.length
        : event.key === "ArrowLeft" ? (index + sections.length - 1) % sections.length
        : event.key === "Home" ? 0 : event.key === "End" ? sections.length - 1 : -1;
      if (next < 0) return;
      event.preventDefault();
      open(sections[next].key);
      event.currentTarget.querySelectorAll<HTMLButtonElement>("[role=tab]")[next]?.focus();
    }}>
      {sections.map(section => <button key={section.key} id={`settings-tab-${section.key}`} role="tab" type="button"
        aria-selected={section === active} aria-controls="settings-panel" tabIndex={section === active ? 0 : -1}
        className={`settings-tab${section === active ? " active" : ""}`} onClick={() => open(section.key)}>
        {section.label}
      </button>)}
    </div>
    <div role="tabpanel" id="settings-panel" aria-labelledby={`settings-tab-${active.key}`} tabIndex={0}>
      {active.content}
    </div>
  </div>;
}
