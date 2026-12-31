import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import { TelegramReason } from "./TelegramReason";
import type { Pairing, Run, Snapshot } from "./types";

export function TelegramDailySummary({ data, pairing, run }: { data: Snapshot; pairing: Pairing; run: Run }) {
  const { t, i18n } = useTranslation("telegram");
  const { daily, assistance } = data;
  const [at, setAt] = useState(daily.atLocal ?? "09:00");
  const zone = assistance.timeZone;
  if (!zone) return null;

  function save(publish: boolean) {
    void run(() => telegramApi.setDaily(data.familyId, {
      pairingId: pairing.id, pairingGeneration: pairing.generation, expectedGrantRevision: daily.grantRevision, expectedJobRevision: daily.jobRevision,
      disclosureRevision: assistance.disclosureRevision, expectedTimeZone: zone!, publish, atLocal: at,
    }));
  }

  const next = daily.publishing && daily.nextAtUtc && new Intl.DateTimeFormat(i18n.resolvedLanguage, { dateStyle: "full", timeStyle: "short", timeZone: zone })
    .format(new Date(daily.nextAtUtc));
  const sentAt = daily.publishing && daily.nextAtUtc && new Intl.DateTimeFormat("en-GB", { timeStyle: "short", timeZone: zone }).format(new Date(daily.nextAtUtc));
  const waits = sentAt && daily.atLocal && sentAt !== daily.atLocal;

  return (
    <section className="telegram-card" aria-labelledby="telegram-daily-title">
      <h3 id="telegram-daily-title">{t("daily.title")}</h3>
      <p role="status">{next ? t("daily.next", { date: next }) : t("daily.off")}</p>
      {waits && <p>{t("daily.waits", { time: daily.atLocal })}</p>}
      {daily.lastReason && daily.lastState !== "Confirmed" && <TelegramReason reason={daily.lastReason} />}
      {daily.canRetry && daily.jobRevision !== null && <div className="telegram-actions">
        <p>{t("daily.retryHelp")}</p>
        <button type="button" className="btn btn-secondary" onClick={() => void run(() => telegramApi.retryDaily(data.familyId, daily.jobRevision!))}>{t("daily.retry")}</button>
      </div>}
      <form className="telegram-form" onSubmit={(event: FormEvent) => { event.preventDefault(); save(true); }}>
        <label className="settings-field">
          <span>{t("daily.time")}</span>
          <input type="time" required value={at} onChange={event => setAt(event.target.value)} />
        </label>
        <div className="telegram-actions">
          {(!daily.publishing || at !== daily.atLocal) && <button type="submit" className="btn btn-primary">{t(daily.publishing ? "daily.change" : "daily.start")}</button>}
          {daily.publishing && <button type="button" className="btn btn-secondary" onClick={() => save(false)}>{t("daily.stop")}</button>}
        </div>
      </form>
    </section>
  );
}
