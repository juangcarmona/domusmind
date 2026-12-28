import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { triggerOperationsApi, type PreviewSlot, type TriggerSchedule } from "./triggerOperationsApi";

export function AgendaTriggerForm({ familyId, onCreated }: { familyId: string; onCreated: (id: string) => void }) {
  const { t, i18n } = useTranslation("agents");
  const [schedule, setSchedule] = useState<TriggerSchedule>({
    atLocal: "",
    timeZoneId: Intl.DateTimeFormat().resolvedOptions().timeZone,
  });
  const [preview, setPreview] = useState<PreviewSlot[]>();
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  function change(field: keyof TriggerSchedule, value: string) {
    setSchedule(current => ({ ...current, [field]: value }));
    setPreview(undefined);
    setFailed(false);
  }

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const submitter = (event.nativeEvent as SubmitEvent).submitter;
    const values = { ...schedule, timeZoneId: schedule.timeZoneId.trim() };
    if (!values.atLocal || !values.timeZoneId) return;
    setBusy(true);
    setFailed(false);
    try {
      if (submitter?.getAttribute("value") === "preview") {
        setPreview((await triggerOperationsApi.preview(values)).occurrences);
      } else {
        const created = await triggerOperationsApi.createAgendaSummary(familyId, values);
        onCreated(created.id);
      }
    } catch { setFailed(true); }
    finally { setBusy(false); }
  }

  return <form className="automation-form" onSubmit={event => { void send(event); }}>
    <p>{t("triggerEditor.disabledOnSave")}</p>
    <div className="automation-form-fields">
      <label>{t("triggerEditor.atLocal")}
        <input type="time" required value={schedule.atLocal} disabled={busy}
          onChange={event => change("atLocal", event.target.value)} />
      </label>
      <label>{t("triggerEditor.timeZone")}
        <input required placeholder="Europe/Madrid" maxLength={100} value={schedule.timeZoneId} disabled={busy}
          onChange={event => change("timeZoneId", event.target.value)} />
      </label>
    </div>
    <div className="automation-actions">
      <button className="c-button c-button--ghost" type="submit" value="preview" disabled={busy}>{t("triggerEditor.preview")}</button>
      <button className="c-button" type="submit" value="save" disabled={busy}>{t("triggerEditor.save")}</button>
    </div>
    {preview && <section aria-label={t("triggerEditor.nextTimes")}>
      <h3>{t("triggerEditor.nextTimes")}</h3>
      <ul>{preview.map(slot => <li key={slot.localDate}>{slot.dueAt
        ? <time dateTime={slot.dueAt}>{new Date(slot.dueAt).toLocaleString(i18n.resolvedLanguage, { timeZone: schedule.timeZoneId })}</time>
        : <>{slot.localDate} · {t("triggerEditor.skipped")}</>}</li>)}</ul>
    </section>}
    {failed && <p role="alert">{t("automationFailed")}</p>}
  </form>;
}
