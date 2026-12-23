import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import { TelegramHouseholdTimeZone } from "./TelegramHouseholdTimeZone";
import { TelegramReason } from "./TelegramReason";
import type { Run, Snapshot } from "./types";

export function TelegramSharedAgenda({ data, run }: { data: Snapshot; run: Run }) {
  const { t, i18n } = useTranslation("telegram");
  const current = data.sharedAgenda;
  const pairing = data.integration.pairing;
  const zone = current.timeZone;
  const legacy = current.legacyPublication;
  const [at, setAt] = useState(current.atLocal ?? (legacy?.timeZone === zone ? legacy.atLocal : "09:00"));
  const [publish, setPublish] = useState(current.publishing);
  const [consent, setConsent] = useState(false);
  const showPause = current.jobId !== null && current.jobRevision !== null
    && (current.publishing || data.publications.jobs.some(job => job.id === current.jobId && job.state === "Enabled"));
  const block = current.legacyTransitionBlock;
  const legacyPresent = !!(legacy || block || current.existingPublicationName);
  const [replace, setReplace] = useState(false);
  const [confirmReplacement, setConfirmReplacement] = useState(false);
  const groupReady = pairing?.state === "Verified" && data.setup.receiverConnected
    && data.integration.enabled && data.reads.disclosures.inboxCaptureUrl !== null;
  const available = !!zone && groupReady;
  const replacing = !!(available && legacy && !block && replace);
  const schedules = legacyPresent ? replacing : publish;
  const canSave = current.consentCurrent || consent;
  const [preview, setPreview] = useState<{ key: string; utc: string | null } | null>(null);
  const previewKey = JSON.stringify([data.familyId, pairing?.generation, zone, at, current.jobRevision, legacy?.id, legacy?.revision]);
  const usesSavedTime = !replacing && current.publishing && at === current.atLocal;
  useEffect(() => {
    if (!available || !schedules || !at || usesSavedTime) return;
    const controller = new AbortController();
    const timer = window.setTimeout(() => {
      void telegramApi.previewSharedAgenda(data.familyId, at, controller.signal).then(result => {
        if (!controller.signal.aborted) setPreview({ key: previewKey, utc: result.nextAtUtc });
      }).catch(() => undefined);
    }, 200);
    return () => { window.clearTimeout(timer); controller.abort(); };
  }, [at, available, data.familyId, previewKey, schedules, usesSavedTime]);

  const nextAtUtc = usesSavedTime ? current.nextAtUtc : preview?.key === previewKey ? preview.utc : null;
  const next = schedules && nextAtUtc && zone
    ? new Intl.DateTimeFormat(i18n.resolvedLanguage, { dateStyle: "full", timeStyle: "short", timeZone: zone })
      .format(new Date(nextAtUtc))
    : null;

  const legacyNext = legacy?.nextAtUtc
    ? new Intl.DateTimeFormat(i18n.resolvedLanguage, { dateStyle: "full", timeStyle: "short", timeZone: legacy.timeZone })
      .format(new Date(legacy.nextAtUtc))
    : null;

  function save() {
    if (!pairing || !zone || !canSave) return;
    const request = {
      pairingId: pairing.id,
      pairingGeneration: pairing.generation,
      expectedGrantRevision: current.grantRevision,
      expectedJobRevision: current.jobRevision,
      disclosureRevision: data.reads.disclosures.revision,
      expectedTimeZone: zone,
      consentToSharedAgenda: !current.consentCurrent && consent,
      atLocal: at,
    };
    if (replacing && legacy) {
      if (!confirmReplacement) return;
      void run(() => telegramApi.replaceAgendaPublication(data.familyId, {
        ...request,
        legacyJobId: legacy.id,
        expectedLegacyRevision: legacy.revision,
        expectedGrantId: current.grantId,
        expectedJobId: current.jobId,
        confirmReplacement,
      }));
    } else {
      void run(() => telegramApi.saveSharedAgenda(data.familyId, { ...request, publish: schedules }));
    }
  }

  return (
    <section className="telegram-shared-agenda" aria-labelledby="telegram-shared-agenda-title">
      <h3 id="telegram-shared-agenda-title">{t("sharedAgenda.title")}</h3>
      {pairing && <p><strong>{pairing.chatTitle}</strong> · @{pairing.botUsername}</p>}
      <p>{t("sharedAgenda.scope")}</p>
      {current.consentCurrent && <p role="status">{t("sharedAgenda.allowed")}</p>}
      {!current.consentCurrent && current.consentReason && <TelegramReason reason={current.consentReason} />}
      {zone && <p>{t("sharedAgenda.confirmedZone", { zone })}</p>}
      {!groupReady && <p>{t("sharedAgenda.needsGroup")}</p>}
      {legacy && (
        <div>
          <h4>{t("sharedAgenda.currentDelivery")}</h4>
          <p>{t("sharedAgenda.legacySchedule", { name: legacy.name, at: legacy.atLocal, zone: legacy.timeZone })}</p>
          {legacyNext && <p>{t("nextRun", { date: legacyNext })}</p>}
        </div>
      )}
      {!legacy && current.existingPublicationName && (
        <p>{t("sharedAgenda.existingJob", { name: current.existingPublicationName })}</p>
      )}
      {block && <TelegramReason reason={block} />}
      {legacyPresent && (!legacy || !!block || !available) && <p>{t("sharedAgenda.keepCurrent")}</p>}
      {groupReady && !zone && (
        <TelegramHouseholdTimeZone key={legacy?.timeZone} familyId={data.familyId} suggestedZone={legacy?.timeZone} run={run} />
      )}
      {available && (
        <form className="telegram-form" onSubmit={(event) => { event.preventDefault(); save(); }}>
          {!current.consentCurrent && (
            <label className="telegram-check">
              <input type="checkbox" checked={consent} onChange={(event) => setConsent(event.target.checked)} />
              {t("sharedAgenda.consent")}
            </label>
          )}
          {legacy && !block && (
            <fieldset>
              <legend>{t("sharedAgenda.deliveryChoice")}</legend>
              <label className="telegram-check">
                <input type="radio" name="agenda-delivery" checked={!replace} onChange={() => {
                  setReplace(false); setConfirmReplacement(false);
                }} />
                {t("sharedAgenda.keep")}
              </label>
              <label className="telegram-check">
                <input type="radio" name="agenda-delivery" checked={replace} onChange={() => setReplace(true)} />
                {t("sharedAgenda.replace")}
              </label>
            </fieldset>
          )}
          {!legacyPresent && (
            <label className="telegram-check">
              <input type="checkbox" checked={publish} onChange={(event) => setPublish(event.target.checked)} />
              {t("sharedAgenda.publish")}
            </label>
          )}
          {(!legacyPresent || replacing) && (
            <label>
              {t("sharedAgenda.hour", { zone })}
              <input type="time" required value={at} onChange={(event) => {
                setAt(event.target.value); setConfirmReplacement(false);
              }} />
            </label>
          )}
          {next && <p>{t(replacing ? "sharedAgenda.nextReplacement" : "nextRun", { date: next })}</p>}
          {!next && schedules && at && <p>{t("sharedAgenda.preview", { at, zone })}</p>}
          {replacing && (
            <label className="telegram-check">
              <input type="checkbox" checked={confirmReplacement} onChange={(event) =>
                setConfirmReplacement(event.target.checked)} />
              {t("sharedAgenda.confirmReplacement", { name: legacy?.name, at, zone })}
            </label>
          )}
          {(!legacyPresent || replacing || !current.consentCurrent) && (
            <button type="submit" className="btn btn-primary" disabled={!canSave || (replacing && !confirmReplacement)}>
              {t(replacing ? "sharedAgenda.submitReplacement" : legacyPresent ? "sharedAgenda.saveReads"
                : current.consentCurrent ? "sharedAgenda.save" : "sharedAgenda.activate")}
            </button>
          )}
        </form>
      )}
      <div className="telegram-actions">
        {!zone && legacy && (
          <button type="button" className="btn btn-secondary"
            onClick={() => void run(() => telegramApi.pauseJob(data.familyId, legacy.id, legacy.revision))}>
            {t("sharedAgenda.pauseLegacy")}
          </button>
        )}
        {showPause && (
          <button type="button" className="btn btn-secondary"
            onClick={() => void run(() => telegramApi.pauseJob(data.familyId, current.jobId!, current.jobRevision!))}>
            {t("sharedAgenda.pause")}
          </button>
        )}
        {current.grantId && current.grantRevision !== null && (
          <button type="button" className="btn btn-secondary" onClick={() => {
            if (window.confirm(t("sharedAgenda.revokeConfirm")))
              void run(() => telegramApi.revokeSharedAgenda(data.familyId, current.grantId!, current.grantRevision!));
          }}>{t("sharedAgenda.revoke")}</button>
        )}
      </div>
      {current.lastState && <p>{t(`states.${current.lastState}`, { defaultValue: t("unknownState") })}</p>}
      {current.lastReason && <TelegramReason reason={current.lastReason} />}
      {current.consentCurrent && pairing && <p>{t("sharedAgenda.ask", { bot: `@${pairing.botUsername}` })}</p>}
    </section>
  );
}
