import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../../auth/AuthProvider";
import { useAppSelector } from "../../../store/hooks";
import { AgendaTriggerForm } from "./AgendaTriggerForm";
import { TriggerPermissions } from "./TriggerPermissions";
import type { ApiError } from "../../../api/request";
import { triggerOperationsApi, type AgentOccurrence, type AgentTrigger, type TriggerAction } from "./triggerOperationsApi";

import "./agent-operations.css";

export function AgentOperationsSection() {
  const { t } = useTranslation("agents");
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const members = useAppSelector(state => state.household.members);
  const { user } = useAuth();
  const [creating, setCreating] = useState(false);
  const [triggers, setTriggers] = useState<AgentTrigger[]>();
  const [failure, setFailure] = useState<number>();
  const [selected, setSelected] = useState("");
  const [refresh, setRefresh] = useState(0);
  const [confirmation, setConfirmation] = useState<TriggerAction>();
  const [busy, setBusy] = useState(false);
  const [actionResult, setActionResult] = useState<"success" | "failed">();
  const trigger = triggers?.find(row => row.id === selected);
  const stateAction = trigger?.state === "enabled" ? "pause"
    : trigger?.state === "paused" ? "resume" : trigger?.state === "disabled" ? "enable" : null;
  const owner = members.find(member => member.authUserId === trigger?.owner);
  const ownerName = owner?.preferredName || owner?.name
    || (trigger?.owner && trigger.owner === user?.userId ? t("triggerEditor.you") : t("triggerEditor.ownerUnavailable"));
  const actionLabels = { enable: t("activateAutomation"), pause: t("pauseAutomation"),
    resume: t("resumeAutomation"), runs: t("runAutomation"), remove: t("triggerEditor.remove") };

  async function apply(action: TriggerAction) {
    if (!trigger || busy) return;
    setBusy(true);
    setActionResult(undefined);
    try {
      await triggerOperationsApi.act(trigger.id, action);
      setConfirmation(undefined);
      if (action === "remove") setSelected("");
      setActionResult("success");
    } catch { setActionResult("failed"); }
    finally {
      setBusy(false);
      setRefresh(value => value + 1);
    }
  }

  useEffect(() => {
    const controller = new AbortController();
    void triggerOperationsApi.triggers(controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setTriggers(result);
        setFailure(undefined);
      }
    }).catch((error: ApiError) => {
      if (!controller.signal.aborted) setFailure(error.status ?? 500);
    });
    return () => controller.abort();
  }, [refresh]);

  return <section className="settings-section automation-panel" aria-labelledby="agent-operations-title">
    <header className="automation-heading">
      <h2 id="agent-operations-title">{t("operations")}</h2>
      {!failure && triggers && familyId && <button className="c-button c-button--ghost" type="button" aria-expanded={creating}
        onClick={() => setCreating(value => !value)}>{t(creating ? "dismiss" : "triggerEditor.new")}</button>}
    </header>
    {creating && !failure && familyId && <AgendaTriggerForm familyId={familyId} onCreated={id => {
      setCreating(false);
      setSelected(id);
      setConfirmation(undefined);
      setActionResult("success");
      setRefresh(value => value + 1);
    }} />}
    {actionResult && <p role={actionResult === "failed" ? "alert" : "status"}>
      {t(actionResult === "failed" ? "automationFailed" : "automationUpdated")}
    </p>}
    {failure ? <p role="alert">{t(failure === 403 ? "operatorsOnly" : "operationLoadFailed")}</p>
      : !triggers ? <p role="status">{t("loadingOperations")}</p>
      : triggers.length === 0 ? <p>{t("noTriggers")}</p>
      : <>
        <ul className="automation-picker" aria-label={t("automations")}>
          {triggers.map(row => <li key={row.id}>
            <button type="button" aria-pressed={selected === row.id} disabled={busy} onClick={() => {
              setSelected(row.id);
              setConfirmation(undefined);
              setActionResult(undefined);
            }}>
              <strong>{t(`jobs.${row.job}`, { defaultValue: row.job })}</strong>
              <span>{row.atLocal} · {row.timeZoneId}</span>
            </button>
          </li>)}
        </ul>
        {trigger && <>
          <dl className="automation-meta">
            <div><dt>{t("triggerEditor.owner")}</dt><dd>{ownerName}</dd></div>
            <div><dt>{t("currentState")}</dt><dd>{t(`triggerState.${trigger.state}`, { defaultValue: trigger.state })}</dd></div>
            {trigger.nextOccurrence && <div><dt>{t("nextRun")}</dt>
              <dd><time dateTime={trigger.nextOccurrence}>{new Date(trigger.nextOccurrence).toLocaleString()}</time></dd></div>}
          </dl>
          {trigger.grants && <TriggerPermissions key={trigger.id} id={trigger.id} current={trigger.grants}
            onChanged={() => setRefresh(value => value + 1)} />}
          <div className="automation-actions">
            {confirmation ? <>
              <button className="c-button" type="button" disabled={busy} onClick={() => { void apply(confirmation); }}>
                {t("confirmAutomation", { action: actionLabels[confirmation] })}
              </button>
              <button className="c-button c-button--ghost" type="button" disabled={busy} onClick={() => setConfirmation(undefined)}>{t("dismiss")}</button>
            </> : <>
              {stateAction && <button className="c-button c-button--ghost" type="button" onClick={() => setConfirmation(stateAction)}>{actionLabels[stateAction]}</button>}
              <button className="c-button c-button--ghost" type="button" onClick={() => setConfirmation("runs")}>{actionLabels.runs}</button>
              <button className="c-button c-button--ghost" type="button" onClick={() => setConfirmation("remove")}>{actionLabels.remove}</button>
            </>}
          </div>
          <TriggerRuns key={trigger.id} id={trigger.id} operationsRevision={refresh} />
        </>}
      </>}
  </section>;
}

function TriggerRuns({ id, operationsRevision }: { id: string; operationsRevision: number }) {
  const { t, i18n } = useTranslation("agents");
  const { user } = useAuth();
  const [runs, setRuns] = useState<AgentOccurrence[]>();
  const [loadFailed, setLoadFailed] = useState(false);
  const [mutationFailed, setMutationFailed] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const [retrying, setRetrying] = useState<string>();
  const [confirm, setConfirm] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();
    void triggerOperationsApi.occurrences(id, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setRuns(result);
        setLoadFailed(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setLoadFailed(true); });
    return () => controller.abort();
  }, [id, refresh, operationsRevision]);

  async function retry(id: string) {
    setRetrying(id);
    setMutationFailed(false);
    try {
      await triggerOperationsApi.retry(id);
      setConfirm(undefined);
    } catch { setMutationFailed(true); }
    finally {
      setRetrying(undefined);
      setRefresh(value => value + 1);
    }
  }

  return <section className="automation-history" aria-label={t("runs")}>
    <header>
      <h3>{t("runs")}</h3>
      <button className="c-button c-button--ghost" type="button" onClick={() => setRefresh(value => value + 1)}>{t("refresh")}</button>
    </header>
    {loadFailed && <p role="alert">{t("operationLoadFailed")}</p>}
    {mutationFailed && <p role="alert">{t("retryFailed")}</p>}
    {!runs && !loadFailed && <p role="status">{t("loadingOperations")}</p>}
    {runs?.length === 0 && <p>{t("noRuns")}</p>}
    {runs && runs.length > 0 && <ul className="automation-runs">
      {[...runs].reverse().map(run => <li key={run.id}>
        <time dateTime={run.dueAt}>{new Date(run.dueAt).toLocaleString(i18n.resolvedLanguage)}</time>
        {" · "}{t(`runStatus.${run.status}`, { defaultValue: run.status })}
        {run.origin && <p className="automation-run-meta">
          {t(`triggerEditor.origins.${run.origin}`)} · {t("triggerEditor.policyRevision", { revision: run.definitionRevision })}
        </p>}
        {run.grants && <p className="automation-run-meta">
          {t("triggerEditor.permissions")}{" · "}
          {(["source", "execution", "publication"] as const).map(grant =>
            `${t(`triggerEditor.grants.${grant}`)}: ${t(run.grants[grant] ? "triggerEditor.allowed" : "triggerEditor.denied")}`).join(" · ")}
        </p>}
        {run.cause && <p>{t(`runCauses.${run.cause}`, { defaultValue: run.cause })}</p>}
        {run.owner === user?.userId && run.status === "did_not_run" && !runs.some(candidate => candidate.retryOf === run.id) && (
          confirm === run.id
            ? <div>
              <button className="c-button c-button--ghost" type="button" disabled={!!retrying} onClick={() => { void retry(run.id); }}>{t("confirmRetry")}</button>
              <button className="c-button c-button--ghost" type="button" disabled={!!retrying} onClick={() => setConfirm(undefined)}>{t("dismiss")}</button>
            </div>
            : <button className="c-button c-button--ghost" type="button" disabled={!!retrying} onClick={() => setConfirm(run.id)}>{t("retry")}</button>
        )}
      </li>)}
    </ul>}
  </section>;
}
