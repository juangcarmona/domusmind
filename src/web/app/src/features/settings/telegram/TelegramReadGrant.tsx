import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import { TelegramDisclosure } from "./TelegramDisclosure";
import { TelegramScopePicker } from "./TelegramScopePicker";
import { TelegramReason } from "./TelegramReason";
import type { Capability, Run, Scope, Snapshot } from "./types";
const capabilities: Capability[] = ["Agenda", "Tasks", "Lists", "Areas"];
export function TelegramReadGrant({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram"); const grant = data.reads.grant;
  const [caps, setCaps] = useState<Capability[]>([]); const [scope, setScope] = useState<Scope | null>(null);
  const [zone, setZone] = useState("Europe/Madrid"); const [days, setDays] = useState(1);
  const [allowHerd, setAllowHerd] = useState(false);
  const [inference, setInference] = useState(false); const [ack, setAck] = useState(false);
  const herdDisclosure = data.reads.disclosures.herdDisclosureRevision;
  const herdScope = caps.includes("Agenda") || caps.includes("Lists");
  const options = data.setup.resources.filter(x => x.capabilities.some(c => caps.includes(c)));
  const validScope = scope && (scope.allSharedResources || scope.resourceIds.length > 0 && scope.resourceIds.length <= 100);
  return <section aria-labelledby="telegram-reads-title">
    <h3 id="telegram-reads-title">{t("readsTitle")}</h3><TelegramDisclosure value={data.reads.disclosures} />
    {grant ? <>
      <p>{grant.capabilities.map(c => t(`capabilities.${c}`)).join(", ")} · {grant.readTimeZone}</p>
      <p>{grant.allSharedResources ? t("allShared") : t("selectedCount", { count: grant.resourceIds.length })}</p>
      <p>{t("expires", { date: new Date(grant.expiresAtUtc).toLocaleString() })} · {t(grant.allowInference ? "inferenceAllowed" : "directOnly")}</p>
      {grant.allowsHerd && <p>{t("herdSpecialist.allowed")}</p>}
      {grant.reason && <TelegramReason reason={grant.reason} />}
      <p>{t("grantEditHelp")}</p>
      <button className="btn btn-secondary" type="button" onClick={() => { if (window.confirm(t("revokeGrantConfirm"))) void run(() => telegramApi.revokeGrant(data.familyId)); }}>{t("revokeGrant")}</button>
    </> : <form className="telegram-form" onSubmit={e => { e.preventDefault(); if (!scope) return; void run(() => telegramApi.grant(data.familyId, { ...scope, capabilities: caps, readTimeZone: zone, expiryDays: days, allowInference: inference, disclosureRevision: data.reads.disclosures.revision, acknowledgeExternalProcessing: ack, herdDisclosureRevision: allowHerd && herdScope ? herdDisclosure : null })); }}>
      <fieldset><legend>{t("capabilityTitle")}</legend>{capabilities.map(c => <label className="telegram-check" key={c}><input type="checkbox" checked={caps.includes(c)} onChange={e => { setCaps(e.target.checked ? [...caps, c] : caps.filter(x => x !== c)); setScope(null); setAck(false); }} />{t(`capabilities.${c}`)}</label>)}</fieldset>
      <TelegramScopePicker value={scope} onChange={s => { setScope(s); setAck(false); }} options={options} />
      {data.setup.resourcesTruncated && <p>{t("optionsTruncated")}</p>}
      <div className="telegram-grid">
        <label className="settings-field"><span>{t("readZone")}</span><input required maxLength={128} value={zone} onChange={e => { setZone(e.target.value); setAck(false); }} /></label>
        <label className="settings-field"><span>{t("expiryDays")}</span><input type="number" min={1} max={30} required value={days} onChange={e => { setDays(Number(e.target.value)); setAck(false); }} /></label>
      </div>
      <label className="telegram-check"><input type="checkbox" checked={inference} disabled={!data.reads.disclosures.providers.length} onChange={e => { setInference(e.target.checked); setAck(false); }} />{t("allowInference")}</label>
      {herdDisclosure && (
        <label className="telegram-check">
          <input type="checkbox" checked={allowHerd && herdScope} disabled={!herdScope}
            onChange={(event) => { setAllowHerd(event.target.checked); setAck(false); }} />
          {t("herdSpecialist.consent")}
        </label>
      )}
      <label className="telegram-check"><input type="checkbox" checked={ack} onChange={e => setAck(e.target.checked)} />{t("grantAcknowledgement")}</label>
      <button className="btn btn-primary" type="submit" disabled={!ack || !validScope || caps.length === 0 || data.integration.pairing?.state !== "Verified" || !data.reads.disclosures.inboxCaptureUrl}>{t("createGrant")}</button>
    </form>}
  </section>;
}
