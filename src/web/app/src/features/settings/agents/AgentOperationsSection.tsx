import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../../auth/AuthProvider";
import type { ApiError } from "../../../api/request";
import { triggerOperationsApi, type AgentOccurrence, type AgentTrigger } from "./triggerOperationsApi";

export function AgentOperationsSection() {
  const { t } = useTranslation("agents");
  const [triggers, setTriggers] = useState<AgentTrigger[]>();
  const [failure, setFailure] = useState<number>();
  const [selected, setSelected] = useState("");

  useEffect(() => {
    const controller = new AbortController();
    void triggerOperationsApi.triggers(controller.signal).then(result => {
      if (!controller.signal.aborted) setTriggers(result);
    }).catch((error: ApiError) => {
      if (!controller.signal.aborted) setFailure(error.status ?? 500);
    });
    return () => controller.abort();
  }, []);

  return <section className="settings-section" aria-labelledby="agent-operations-title">
    <h2 id="agent-operations-title">{t("operations")}</h2>
    {failure ? <p role="alert">{t(failure === 403 ? "operatorsOnly" : "operationLoadFailed")}</p>
      : !triggers ? <p role="status">{t("loadingOperations")}</p>
      : triggers.length === 0 ? <p>{t("noTriggers")}</p>
      : <>
        <label htmlFor="agent-trigger">{t("trigger")}</label>
        <select id="agent-trigger" value={selected} onChange={event => setSelected(event.target.value)}>
          <option value="">{t("chooseTrigger")}</option>
          {triggers.map(trigger => <option value={trigger.id} key={trigger.id}>
            {t(`jobs.${trigger.job}`, { defaultValue: trigger.job })} · {trigger.atLocal} · {trigger.timeZoneId}
          </option>)}
        </select>
        {selected && <TriggerRuns key={selected} id={selected} />}
      </>}
  </section>;
}

function TriggerRuns({ id }: { id: string }) {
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
  }, [id, refresh]);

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

  return <section aria-label={t("runs")}>
    <h3>{t("runs")}</h3>
    <button type="button" onClick={() => setRefresh(value => value + 1)}>{t("refresh")}</button>
    {loadFailed && <p role="alert">{t("operationLoadFailed")}</p>}
    {mutationFailed && <p role="alert">{t("retryFailed")}</p>}
    {!runs && !loadFailed && <p role="status">{t("loadingOperations")}</p>}
    {runs?.length === 0 && <p>{t("noRuns")}</p>}
    {runs && runs.length > 0 && <ul>
      {[...runs].reverse().map(run => <li key={run.id}>
        <time dateTime={run.dueAt}>{new Date(run.dueAt).toLocaleString(i18n.resolvedLanguage)}</time>
        {" · "}{t(`runStatus.${run.status}`, { defaultValue: run.status })}
        {run.cause && <p>{t(`runCauses.${run.cause}`, { defaultValue: run.cause })}</p>}
        {run.owner === user?.userId && run.status === "did_not_run" && !runs.some(candidate => candidate.retryOf === run.id) && (
          confirm === run.id
            ? <div>
              <button type="button" disabled={!!retrying} onClick={() => { void retry(run.id); }}>{t("confirmRetry")}</button>
              <button type="button" disabled={!!retrying} onClick={() => setConfirm(undefined)}>{t("dismiss")}</button>
            </div>
            : <button type="button" disabled={!!retrying} onClick={() => setConfirm(run.id)}>{t("retry")}</button>
        )}
      </li>)}
    </ul>}
  </section>;
}
