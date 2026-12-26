import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { agentRequestsApi, isPending, type AgentRequest, type RequestStatus } from "./agentRequestsApi";

const QuestionLimit = 4000;

export function AgentRequestPanel() {
  const { t } = useTranslation("agents");
  const [question, setQuestion] = useState("");
  const [result, setResult] = useState<AgentRequest>();
  const [sending, setSending] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [failed, setFailed] = useState(false);
  const [pollAttempt, setPollAttempt] = useState(0);
  const [connectionLost, setConnectionLost] = useState(false);
  const submission = useRef<{ text: string; key: string } | null>(null);
  const liveId = result && isPending(result.status) ? result.id : undefined;

  useEffect(() => {
    if (!liveId) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;
    async function read(id: string) {
      try {
        const response = await agentRequestsApi.get(id, controller.signal);
        if (controller.signal.aborted) return;
        setResult(response);
        setConnectionLost(false);
        if (isPending(response.status)) timer = setTimeout(() => { void read(id); }, 1500);
      } catch {
        if (!controller.signal.aborted) setConnectionLost(true);
      }
    }
    void read(liveId);
    return () => {
      controller.abort();
      clearTimeout(timer);
    };
  }, [liveId, pollAttempt]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const text = question.trim();
    if (!text || text.length > QuestionLimit || sending || liveId) return;
    if (submission.current?.text !== text) submission.current = { text, key: crypto.randomUUID() };
    setSending(true);
    setFailed(false);
    setConnectionLost(false);
    try {
      const receipt = await agentRequestsApi.submit(text, submission.current.key);
      submission.current = null;
      setResult({ ...receipt, outcomeCode: null, answer: null, answeredBy: null, contributions: [] });
      setQuestion("");
    } catch {
      setFailed(true);
    } finally {
      setSending(false);
    }
  }

  async function cancel() {
    if (!liveId || cancelling) return;
    setCancelling(true);
    setFailed(false);
    try { await agentRequestsApi.cancel(liveId); }
    catch { setFailed(true); }
    finally {
      setCancelling(false);
      setPollAttempt(value => value + 1);
    }
  }

  const statusLabel = (status: RequestStatus) => t(`status.${status}`);

  return <section className="chats-conversation chats-agent-request" aria-labelledby="agent-request-title">
    <header><h2 id="agent-request-title">{t("ask")}</h2><p>{t("requestDescription")}</p></header>
    {result && <div className="chats-messages">
      <p role="status">{statusLabel(result.status)}</p>
      {result.answer && <article className="chats-message assistant">
        <strong>{t("answer")}</strong><p>{result.answer}</p>
        {result.answeredBy && <small className="chats-provider-disclosure">{result.answeredBy.endpoint}</small>}
      </article>}
      {result.contributions.length > 0 && <ul aria-label={t("contributors")}>
        {result.contributions.map(part => <li key={JSON.stringify([part.agent, part.part])}>
          {part.agent}{part.part ? ` · ${part.part}` : ""} · {t(`contribution.${part.status}`, { defaultValue: part.status })}
        </li>)}
      </ul>}
      {liveId && <div><button className="chats-secondary" type="button" disabled={cancelling} onClick={() => { void cancel(); }}>{t("cancel")}</button></div>}
    </div>}
    {connectionLost && <div className="chats-alert" role="alert">
      {t("connectionLost")} <button type="button" onClick={() => setPollAttempt(value => value + 1)}>{t("refresh")}</button>
    </div>}
    {failed && <p className="chats-alert" role="alert">{t("actionFailed")}</p>}
    <form className="chats-compose" onSubmit={event => { void submit(event); }}>
      <label htmlFor="agent-request-question">{t("question")}</label>
      <textarea id="agent-request-question" value={question} onChange={event => setQuestion(event.target.value)} maxLength={QuestionLimit} required />
      <button type="submit" disabled={!question.trim() || sending || !!liveId}>{sending ? t("sending") : t("send")}</button>
    </form>
  </section>;
}
