import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { agentRequestsApi } from "../../chats/agents/agentRequestsApi";
import type { ApiError } from "../../../api/request";
import { SkillVersionReview } from "./SkillVersionReview";
import { SkillRollback } from "./SkillRollback";
import { skillProposalsApi, type ProposalStatus, type SkillNotice, type SkillProposal } from "./skillProposalsApi";

type ProposalMode = "write" | "ask";

const initialProposal: SkillProposal = { format: "markdown", content: "", summary: "" };

export function AgentSkillProposals({ skill, agentName }: { skill: string; agentName: string }) {
  const { t, i18n } = useTranslation("agents");
  const [notices, setNotices] = useState<SkillNotice[]>();
  const [accessFailure, setAccessFailure] = useState<number>();
  const [draft, setDraft] = useState(initialProposal);
  const [mode, setMode] = useState<ProposalMode>();
  const [submittedMode, setSubmittedMode] = useState<ProposalMode>("write");
  const [agentAnswer, setAgentAnswer] = useState<string>();
  const [status, setStatus] = useState<ProposalStatus>();
  const [submitting, setSubmitting] = useState(false);
  const [submitFailed, setSubmitFailed] = useState(false);
  const [pollFailed, setPollFailed] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const summaryField = useRef<HTMLTextAreaElement>(null);
  const submission = useRef<{ fingerprint: string; key: string } | undefined>(undefined);
  const pendingId = status && ["queued", "claimed"].includes(status.status) ? status.id : undefined;
  const terminalWorkId = pendingId ? undefined : status?.id;

  useEffect(() => {
    const controller = new AbortController();
    void skillProposalsApi.listNotices(controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setAccessFailure(undefined);
        setNotices(result.filter(notice => notice.skill === skill));
      }
    }).catch((error: ApiError) => { if (!controller.signal.aborted) setAccessFailure(error.status ?? 500); });
    return () => controller.abort();
  }, [skill, terminalWorkId, refresh]);

  useEffect(() => {
    if (!pendingId) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout>;
    async function read(id: string) {
      try {
        let result: ProposalStatus;
        if (submittedMode === "ask") {
          const answer = await agentRequestsApi.get(id, controller.signal);
          if (controller.signal.aborted) return;
          setAgentAnswer(answer.answer ?? undefined);
          result = { ...answer, outcome: answer.status === "completed" ? "agentCompleted" : null, failureCode: answer.outcomeCode };
        } else {
          result = await skillProposalsApi.status(id, controller.signal);
          if (controller.signal.aborted) return;
        }
        setStatus(result);
        setPollFailed(false);
        if (["queued", "claimed"].includes(result.status)) timer = setTimeout(() => { void read(id); }, 2000);
      } catch {
        if (!controller.signal.aborted) setPollFailed(true);
      }
    }
    void read(pendingId);
    return () => { controller.abort(); clearTimeout(timer); };
  }, [pendingId, refresh, submittedMode]);

  useEffect(() => {
    if (mode) summaryField.current?.focus();
  }, [mode]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!mode || submitting || pendingId || !draft.summary.trim() || (mode === "write" && !draft.content.trim())) return;
    setSubmitting(true);
    setAgentAnswer(undefined);
    setSubmitFailed(false);
    try {
      const proposal = { ...draft, summary: draft.summary.trim() };
      const fingerprint = JSON.stringify([mode, proposal]);
      if (submission.current?.fingerprint !== fingerprint) submission.current = { fingerprint, key: crypto.randomUUID() };
      const result = mode === "ask"
        ? await agentRequestsApi.submit(proposal.summary, submission.current.key, skill, true)
        : await skillProposalsApi.submit(skill, proposal, submission.current.key);
      submission.current = undefined;
      setSubmittedMode(mode);
      setStatus({ ...result, outcome: null, failureCode: null });
    } catch { setSubmitFailed(true); }
    finally { setSubmitting(false); }
  }

  return <section className="agent-skills" aria-labelledby="agent-skills-title">
    <h3 id="agent-skills-title">{t("skills.title")}</h3>
    {accessFailure ? <p role="status">{t(accessFailure === 403 ? "skills.operatorRequired" : "skills.loadFailed")}</p>
      : !notices ? <p role="status">{t("skills.loading")}</p> : <>
        <div className="agent-skill-actions">
          <button type="button" className="c-button"
            aria-expanded={mode === "ask"} aria-controls={mode === "ask" ? "agent-skill-proposal" : undefined}
            disabled={submitting || !!pendingId} onClick={() => setMode(mode === "ask" ? undefined : "ask")}>
            {t("skills.ask", { agent: agentName })}
          </button>
          <button type="button" className="c-button c-button--ghost"
            aria-expanded={mode === "write"} aria-controls={mode === "write" ? "agent-skill-proposal" : undefined}
            disabled={submitting || !!pendingId} onClick={() => setMode(mode === "write" ? undefined : "write")}>
            {t("skills.write")}
          </button>
        </div>
        {mode && <form id="agent-skill-proposal" onSubmit={event => { void submit(event); }} className="agent-skill-form">
            <label>{t(mode === "ask" ? "skills.requestedChange" : "skills.summary")}
              <textarea ref={summaryField} rows={3} value={draft.summary} maxLength={500} required
                onChange={event => setDraft(value => ({ ...value, summary: event.target.value }))} />
            </label>
            {mode === "write" && <>
            <label>{t("skills.format")}
              <select value={draft.format} onChange={event => {
                const format = event.currentTarget.value as SkillProposal["format"];
                setDraft(value => ({ ...value, format }));
              }}>
                <option value="markdown">Markdown</option><option value="json">JSON</option><option value="yaml">YAML</option>
              </select>
            </label>
            <label>{t("skills.instructions")}
              <textarea rows={7} value={draft.content} maxLength={16384} required
                onChange={event => setDraft(value => ({ ...value, content: event.target.value }))} />
            </label>
            </>}
            <div><button className="c-button" type="submit"
              disabled={submitting || !!pendingId || !draft.summary.trim() || (mode === "write" && !draft.content.trim())}>
              {t(mode === "ask" ? "skills.request" : "skills.submit")}
            </button></div>
        </form>}
        {status && <p role="status">{t(`skills.outcomes.${status.outcome ?? status.status}`, {
          defaultValue: t("skills.outcomes.unknown"),
        })}</p>}
        {agentAnswer && <p className="agent-skill-answer">{agentAnswer}</p>}
        {submitFailed && <p role="alert">{t("skills.submitFailed")}</p>}
        {pollFailed && <div role="alert">{t("skills.pollFailed")}{" "}
          <button type="button" className="c-button c-button--ghost" onClick={() => setRefresh(value => value + 1)}>
            {t("refresh")}
          </button>
        </div>}
        <button type="button" className="c-button c-button--ghost" onClick={() => setRefresh(value => value + 1)}>
          {t("skills.refreshNotices")}
        </button>
        {notices.length > 0 && <ul className="agent-skill-notices" aria-label={t("skills.notices")}>
          {notices.map(notice => <li key={notice.id}>
            <strong>{t(`skills.noticeKinds.${notice.kind}`, { defaultValue: notice.kind })}</strong>
            <time dateTime={notice.at}>{new Date(notice.at).toLocaleString(i18n.resolvedLanguage)}</time>
            {notice.kind !== "skill_unverified" && notice.kind !== "skill_post_check_unverified" &&
              <span>{t(`skills.reach.${notice.reach}`, { defaultValue: notice.reach })}</span>}
            {notice.kind === "skill_waiting" && <SkillVersionReview notice={notice}
              refresh={() => setRefresh(value => value + 1)} />}
          </li>)}
        </ul>}
        <SkillRollback key={skill} skill={skill} />
      </>}
  </section>;
}
