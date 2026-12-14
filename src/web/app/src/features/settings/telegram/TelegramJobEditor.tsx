import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import { TelegramScopePicker } from "./TelegramScopePicker";
import type { Job, Run, Scope, Snapshot } from "./types";

export function TelegramJobEditor({ data, job, run, onSaved }: { data: Snapshot; job?: Job; run: Run; onSaved: () => void }) {
  const { t } = useTranslation("telegram"); const grant = data.reads.grant;
  const [name, setName] = useState(job?.name ?? t("defaultJobName")); const [zone, setZone] = useState(job?.timeZone ?? "Europe/Madrid");
  const [at, setAt] = useState(job?.atLocal ?? "09:00"); const [start, setStart] = useState(job?.quietStart ?? "22:00"); const [end, setEnd] = useState(job?.quietEnd ?? "08:00");
  const [scope, setScope] = useState<Scope | null>(job ? { allSharedResources: job.allSharedResources, resourceIds: job.resourceIds } : null);
  const options = data.setup.resources.filter(x => x.capabilities.includes("Agenda") && (grant?.allSharedResources || grant?.resourceIds.includes(x.id)));
  const valid = grant?.isCurrent && grant.capabilities.includes("Agenda") && scope && (scope.allSharedResources ? grant.allSharedResources : scope.resourceIds.length > 0 && scope.resourceIds.length <= 100) && start !== end;
  return <form className="telegram-form" onSubmit={async e => { e.preventDefault(); if (!grant || !scope || !valid) return;
    const body = { name, grantId: grant.id, ...scope, timeZone: zone, atLocal: at, quietStart: start, quietEnd: end, expectedRevision: job?.revision ?? 0 };
    const result = await run(() => job ? telegramApi.editJob(data.familyId, job.id, body) : telegramApi.createJob(data.familyId, body)); if (result) onSaved();
  }}>
    <p>{t("dailyProducer")}</p>
    <label className="settings-field"><span>{t("jobName")}</span><input required maxLength={80} value={name} onChange={e => setName(e.target.value)} /></label>
    <TelegramScopePicker value={scope} onChange={setScope} options={options} allowAll={grant?.allSharedResources} />
    <div className="telegram-grid">
      <label className="settings-field"><span>{t("timeZone")}</span><input required maxLength={128} value={zone} onChange={e => setZone(e.target.value)} /></label>
      <label className="settings-field"><span>{t("dailyAt")}</span><input type="time" required value={at} onChange={e => setAt(e.target.value)} /></label>
      <label className="settings-field"><span>{t("quietStart")}</span><input type="time" required value={start} onChange={e => setStart(e.target.value)} /></label>
      <label className="settings-field"><span>{t("quietEnd")}</span><input type="time" required value={end} onChange={e => setEnd(e.target.value)} /></label>
    </div>
    <p>{t("scheduleHelp")}</p>
    <div className="telegram-actions"><button className="btn btn-primary" type="submit" disabled={!valid}>{t(job ? "saveDisabled" : "createDisabled")}</button><button className="btn btn-secondary" type="button" onClick={onSaved}>{t("cancel")}</button></div>
  </form>;
}
