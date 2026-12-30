import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { householdTimeZoneConfirmed } from "../../../store/householdSlice";
import { useAppDispatch } from "../../../store/hooks";
import { telegramApi } from "./telegramApi";
import { TelegramReason } from "./TelegramReason";
import type { Pairing, Run, Snapshot } from "./types";

/** The one decision that lets the bot help in the verified group. */
export function TelegramAssistance({ data, pairing, run }: { data: Snapshot; pairing: Pairing; run: Run }) {
  const { t } = useTranslation("telegram");
  const { allowed, reason, timeZone, disclosureRevision, models } = data.assistance;

  function change(allow: boolean) {
    void run(() => telegramApi.setAssistance(data.familyId, {
      pairingId: pairing.id, pairingGeneration: pairing.generation, disclosureRevision, allow,
    }));
  }

  return (
    <section className="telegram-card" aria-labelledby="telegram-assistance-title">
      <h3 id="telegram-assistance-title">{t("assistance.title")}</h3>
      <p role="status">{t(allowed ? "assistance.on" : "assistance.off")}</p>
      <p>{t("assistance.scope")}</p>
      {models.length > 0
        ? <p>{models.map(item => t("assistance.model", { model: item.model, place: t(item.hosting === "Local" ? "assistance.local" : "assistance.hosted") })).join(" ")}</p>
        : <p>{t("assistance.noModel")}</p>}
      {!allowed && reason && <TelegramReason reason={reason} />}
      {!timeZone ? <TimeZoneForm familyId={data.familyId} run={run} /> : allowed
        ? <button type="button" className="btn btn-secondary" onClick={() => change(false)}>{t("assistance.stop")}</button>
        : <button type="button" className="btn btn-primary" onClick={() => change(true)}>{t("assistance.start")}</button>}
    </section>
  );
}

function TimeZoneForm({ familyId, run }: { familyId: string; run: Run }) {
  const { t } = useTranslation("telegram");
  const dispatch = useAppDispatch();
  const [zone, setZone] = useState(Intl.DateTimeFormat().resolvedOptions().timeZone);

  function save(event: FormEvent) {
    event.preventDefault();
    void run(async () => {
      const confirmed = await telegramApi.setTimeZone(familyId, zone);
      dispatch(householdTimeZoneConfirmed({ familyId, timeZoneId: confirmed.timeZoneId }));
    });
  }

  return (
    <form className="telegram-form" onSubmit={save}>
      <label className="settings-field">
        <span>{t("assistance.zone")}</span>
        <select value={zone} onChange={event => setZone(event.target.value)}>
          {[...new Set([zone, ...Intl.supportedValuesOf("timeZone")])].map(option => <option key={option}>{option}</option>)}
        </select>
      </label>
      <button type="submit" className="btn btn-primary">{t("assistance.confirmZone")}</button>
    </form>
  );
}
