import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import { TelegramJobEditor } from "./TelegramJobEditor";
import { TelegramReason } from "./TelegramReason";
import type { Job, Run, Snapshot } from "./types";
function time(value: string, zone: string) { try { return new Date(value).toLocaleString(undefined, { timeZone: zone }); } catch { return new Date(value).toLocaleString(); } }
function JobRow({ data, job, run }: { data: Snapshot; job: Job; run: Run }) {
  const { t } = useTranslation("telegram"); const [editing, setEditing] = useState(false); const [ack, setAck] = useState(false);
  const grant = data.reads.grant; const canEnable = grant?.id === job.grantId && grant.isCurrent;
  return <article className="telegram-job">
    <h4>{job.name}</h4><p>{t(`states.${job.state}`, { defaultValue: t("unknownState") })} · {t("dailyAtValue", { at: job.atLocal, zone: job.timeZone })}</p>
    <p>{job.allSharedResources ? t("allShared") : t("selectedCount", { count: job.resourceIds.length })}</p>
    <p>{t("quietValue", { start: job.quietStart, end: job.quietEnd })}</p>
    {job.reason && <TelegramReason reason={job.reason} />}
    {job.nextAtUtc && <p>{t(job.state === "Enabled" ? "nextRun" : "nextPreview", { date: time(job.nextAtUtc, job.timeZone) })}</p>}
    {job.lastState ? <><p>{t("lastRun", { state: t(`states.${job.lastState}`, { defaultValue: t("unknownState") }), date: job.lastAtUtc ? time(job.lastAtUtc, job.timeZone) : "" })}</p>{job.lastReason && <TelegramReason reason={job.lastReason} />}</> : <p>{t("noRuns")}</p>}
    {job.state !== "Revoked" && <>
      {!canEnable && <p>{t("jobNeedsCurrentGrant")}</p>}
      {editing ? <TelegramJobEditor data={data} job={job} run={run} onSaved={() => setEditing(false)} /> : <div className="telegram-actions">
        <button className="btn btn-secondary" type="button" onClick={() => setEditing(true)} disabled={!grant?.isCurrent}>{t("edit")}</button>
        {job.state === "Enabled" && <button className="btn btn-secondary" type="button" onClick={() => void run(() => telegramApi.pauseJob(data.familyId, job.id, job.revision))}>{t("pause")}</button>}
        <button className="btn btn-secondary" type="button" onClick={() => { if (window.confirm(t("revokeJobConfirm"))) void run(() => telegramApi.revokeJob(data.familyId, job.id, job.revision)); }}>{t("revokeJob")}</button>
      </div>}
      {job.state !== "Enabled" && !editing && <div className="telegram-form">
        <label className="telegram-check"><input type="checkbox" checked={ack} disabled={!canEnable} onChange={e => setAck(e.target.checked)} />{t("jobAcknowledgement", { name: job.name, at: job.atLocal, zone: job.timeZone })}</label>
        <button className="btn btn-primary" type="button" disabled={!ack || !canEnable} onClick={() => void run(() => telegramApi.enableJob(data.familyId, job.id, job.revision, data.reads.disclosures.revision))}>{t("enable")}</button>
      </div>}
    </>}
  </article>;
}
export function TelegramJobs({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram"); const [creating, setCreating] = useState(false);
  const jobs = data.publications.jobs.filter(job => !job.isSharedAgendaSchedule);
  return <section aria-labelledby="telegram-jobs-title"><h3 id="telegram-jobs-title">{t("jobsTitle")}</h3><p>{t("jobsHelp")}</p>
    {!jobs.length && <p>{t("noJobs")}</p>}
    {jobs.map(job => <JobRow key={`${job.id}:${job.revision}:${data.reads.disclosures.revision}`} data={data} job={job} run={run} />)}
    {creating ? <TelegramJobEditor data={data} run={run} onSaved={() => setCreating(false)} /> : <button className="btn btn-secondary" type="button" disabled={!data.reads.grant?.isCurrent || !data.reads.grant.capabilities.includes("Agenda")} onClick={() => setCreating(true)}>{t("newJob")}</button>}
  </section>;
}
