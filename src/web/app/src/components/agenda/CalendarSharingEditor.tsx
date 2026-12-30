import { useState } from "react";
import { useTranslation } from "react-i18next";
import type { CalendarSharingChoice } from "../../api/externalCalendarApi";

interface Props {
  initial: CalendarSharingChoice;
  allowInherit?: boolean;
  onSave: (choice: CalendarSharingChoice) => Promise<void>;
}

export function CalendarSharingEditor({ initial, allowInherit = false, onSave }: Props) {
  const { t } = useTranslation("agenda");
  const { t: tSettings } = useTranslation("settings");
  const [shareWithHousehold, setShareWithHousehold] = useState(initial.shareWithHousehold);
  const [mode, setMode] = useState(initial.mode);
  const [label, setLabel] = useState(initial.label ?? "");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(false);

  async function save() {
    setSaving(true);
    setError(false);
    try {
      await onSave({ mode, label: mode === "label" ? label.trim() : null, shareWithHousehold });
    } catch {
      setError(true);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="calendar-sharing-editor">
      {shareWithHousehold !== undefined && (
        <label>
          <input type="checkbox" checked={shareWithHousehold}
            onChange={(event) => setShareWithHousehold(event.target.checked)} />
          {tSettings("connectedCalendars.shareWithHousehold")}
        </label>
      )}
      <label>
        {t("sharing.detail", "Family visibility")}
        <select value={mode} onChange={(event) => setMode(event.target.value as CalendarSharingChoice["mode"])}>
          {allowInherit && <option value="inherit">{t("sharing.inherit", "Calendar default")}</option>}
          <option value="full">{t("sharing.full", "Full details")}</option>
          <option value="label">{t("sharing.label", "Show a label and time")}</option>
        </select>
      </label>
      {mode === "label" && (
        <label>
          {t("sharing.labelText", "Label, for example Work")}
          <input value={label} maxLength={120} onChange={(event) => setLabel(event.target.value)} />
        </label>
      )}
      <p>{t("sharing.providerPrivate", "Outlook-private events and events awaiting a privacy check show only Busy and their time.")}</p>
      {allowInherit && <p>{t("sharing.identityWarning", "If Outlook recreates or moves an event, its individual choice may be lost and the new calendar default applies. If that default shows full details, the original details may become visible. For sensitive events, use a reduced calendar default.")}</p>}
      {error && <p role="alert">{t("sharing.saveError", "Could not save visibility. Please try again.")}</p>}
      <button type="button" className="btn btn-secondary btn-sm" disabled={saving || (mode === "label" && !label.trim())} onClick={save}>
        {saving ? t("sharing.saving", "Saving…") : t("sharing.save", "Save visibility")}
      </button>
    </div>
  );
}
