import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../../auth/AuthProvider";
import { triggerOperationsApi, type AgentOccurrence } from "./triggerOperationsApi";

export function TriggerRuns({ id, operationsRevision, publicationGranted }: {
  id: string; operationsRevision: number; publicationGranted: boolean;
}) {
  const { t, i18n } = useTranslation("agents");
  const { user } = useAuth();
  const [runs, setRuns] = useState<AgentOccurrence[]>();
  const [loadFailed, setLoadFailed] = useState(false);
  const [mutationFailed, setMutationFailed] = useState<"publish" | "retry">();
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [confirm, setConfirm] = useState<{ id: string; action: "publish" | "retry" }>();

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

  async function execute(id: string, action: "publish" | "retry") {
    if (busy) return;
    setBusy(true);
    setMutationFailed(undefined);
    try {
      await triggerOperationsApi[action](id);
      setConfirm(undefined);
    } catch { setMutationFailed(action); }
    finally { setBusy(false); setRefresh(value => value + 1); }
  }

  return <section className="automation-history" aria-label={t("runs")}>
    <header>
      <h3>{t("runs")}</h3>
      <button className="c-button c-button--ghost" type="button" onClick={() => setRefresh(value => value + 1)}>{t("refresh")}</button>
    </header>
    {loadFailed && <p role="alert">{t("operationLoadFailed")}</p>}
    {mutationFailed && <p role="alert">{t(mutationFailed === "publish" ? "triggerEditor.publishFailed" : "retryFailed")}</p>}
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
        {run.delivery && run.delivery !== "none" && <p className="automation-run-meta">
          {t(`triggerEditor.delivery.${run.delivery}`, { defaultValue: run.delivery })}
        </p>}
        {run.draft && <details className="automation-draft">
          <summary>{t("triggerEditor.viewDraft")}</summary>
          <p>{run.draft}</p>
          {publicationGranted && run.result === "summarised"
            && !["delivered", "claimed"].includes(run.delivery) && (confirm?.id === run.id && confirm.action === "publish"
            ? <div className="automation-actions">
              <button type="button" className="c-button" disabled={busy} onClick={() => { void execute(run.id, "publish"); }}>
                {t("triggerEditor.confirmPublish")}
              </button>
              <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setConfirm(undefined)}>{t("dismiss")}</button>
            </div>
            : <button className="c-button c-button--ghost" type="button" disabled={busy}
              onClick={() => setConfirm({ id: run.id, action: "publish" })}>{t("triggerEditor.publish")}</button>)}
        </details>}
        {run.owner === user?.userId && run.status === "did_not_run" && !runs.some(candidate => candidate.retryOf === run.id) && (
          confirm?.id === run.id && confirm.action === "retry"
            ? <div>
              <button className="c-button c-button--ghost" type="button" disabled={busy} onClick={() => { void execute(run.id, "retry"); }}>{t("confirmRetry")}</button>
              <button className="c-button c-button--ghost" type="button" disabled={busy} onClick={() => setConfirm(undefined)}>{t("dismiss")}</button>
            </div>
            : <button className="c-button c-button--ghost" type="button" disabled={busy} onClick={() => setConfirm({ id: run.id, action: "retry" })}>{t("retry")}</button>
        )}
      </li>)}
    </ul>}
  </section>;
}
