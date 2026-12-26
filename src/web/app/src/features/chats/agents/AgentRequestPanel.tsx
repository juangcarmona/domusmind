import { useEffect, useRef, useState, type FormEvent } from "react";
import { useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import owl from "../../agents/portraits/owl.svg";
import beaver from "../../agents/portraits/beaver.svg";
import { listFamilyAgents, type FamilyAgent } from "../../agents/agentsApi";
import { HomeActionOffers } from "../homes/HomeActionOffers";
import { AgentActivity } from "./AgentActivity";
import { agentRequestsApi, isPending, type AgentRequest, type RequestStatus } from "./agentRequestsApi";

const QuestionLimit = 4000;
const portraits: Record<string, string> = { owl, beaver };

export function AgentRequestPanel() {
  const { t } = useTranslation("agents");
  const [params, setParams] = useSearchParams();
  const [agents, setAgents] = useState<FamilyAgent[]>();
  const [catalogUnavailable, setCatalogUnavailable] = useState(false);
  const preferred = params.get("agent") ?? "owl";
  const agentId = agents?.find(agent => agent.id === preferred)?.id ?? agents?.[0]?.id ?? "owl";
  const agentName = (id: string) => t(`catalog.${id}.name`, { defaultValue: id });
  const [question, setQuestion] = useState("");
  const [submittedText, setSubmittedText] = useState("");
  const messages = useRef<HTMLDivElement>(null);
  const [responseRevision, setResponseRevision] = useState(0);
  const [result, setResult] = useState<AgentRequest>();
  const [sending, setSending] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [failed, setFailed] = useState(false);
  const [pollAttempt, setPollAttempt] = useState(0);
  const [connectionLost, setConnectionLost] = useState(false);
  const submission = useRef<{ text: string; key: string; agent: string } | null>(null);
  const liveId = result && isPending(result.status) ? result.id : undefined;

  useEffect(() => {
    const controller = new AbortController();
    void listFamilyAgents(controller.signal).then(result => {
      if (!controller.signal.aborted) setAgents(result);
    }).catch(() => { if (!controller.signal.aborted) setCatalogUnavailable(true); });
    return () => controller.abort();
  }, []);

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
        else setResponseRevision(value => value + 1);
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

  useEffect(() => {
    const stream = messages.current;
    if (stream) stream.scrollTop = stream.scrollHeight;
  }, [result]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const text = question.trim();
    if (!text || text.length > QuestionLimit || sending || liveId) return;
    if (submission.current?.text !== text || submission.current.agent !== agentId)
      submission.current = { text, key: crypto.randomUUID(), agent: agentId };
    setSending(true);
    setFailed(false);
    setConnectionLost(false);
    try {
      const receipt = await agentRequestsApi.submit(text, submission.current.key, agentId);
      submission.current = null;
      setResult({ ...receipt, agent: agentId, documentsConsulted: false, outcomeCode: null, answer: null, answeredBy: null, contributions: [] });
      setSubmittedText(text);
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
    <div className="chat-stream" ref={messages}>
      {!result && <div className="chat-empty">
        {portraits[agentId] && <img src={portraits[agentId]} alt="" width="56" height="56" />}
        <h2 id="agent-request-title">{t("chatWith", { agent: agentName(agentId) })}</h2>
      </div>}
      {result && <div className="chats-messages">
        <h2 id="agent-request-title" className="u-visually-hidden">{t("chatWith", { agent: agentName(result.agent) })}</h2>
        <article className="chats-message chat-question"><p>{submittedText}</p></article>
        <p role="status">{statusLabel(result.status)}</p>
        {result.answer && <article className="chats-message assistant">
          <strong>{agentName(result.agent)}</strong><p>{result.answer}</p>
          {result.answeredBy && <small className="chats-provider-disclosure">{result.answeredBy.endpoint}</small>}
        </article>}
        <AgentActivity request={result} />
        {liveId && <div>
          <button className="chats-secondary" type="button" disabled={cancelling} onClick={() => { void cancel(); }}>
            {t("cancel")}
          </button>
        </div>}
      </div>}
      <HomeActionOffers responseRevision={responseRevision} />
      {connectionLost && <div className="chats-alert" role="alert">
        {t("connectionLost")} <button type="button" onClick={() => setPollAttempt(value => value + 1)}>{t("refresh")}</button>
      </div>}
      {failed && <p className="chats-alert" role="alert">{t("actionFailed")}</p>}
    </div>
    <form className="chats-compose" onSubmit={event => { void submit(event); }}>
      <label className="u-visually-hidden" htmlFor="agent-request-question">{t("question")}</label>
      <textarea id="agent-request-question" value={question} onChange={event => setQuestion(event.target.value)}
        placeholder={t("messageAgent", { agent: agentName(agentId) })} maxLength={QuestionLimit} rows={1} required />
      {agents && agents.length > 1 && <div className="chat-agent-select">
        <label className="u-visually-hidden" htmlFor="chat-agent">{t("selectAgentLabel")}</label>
        <select id="chat-agent" value={agentId} disabled={sending || !!liveId} onChange={event => {
          const chosen = event.currentTarget.value;
          setParams(current => { const next = new URLSearchParams(current); next.set("agent", chosen); return next; }, { replace: true });
        }}>
          {agents.map(agent => <option key={agent.id} value={agent.id}>{agentName(agent.id)}</option>)}
        </select>
      </div>}
      {catalogUnavailable && <span className="u-visually-hidden" role="status">{t("directoryFailed")}</span>}
      <button className="chat-send" type="submit" aria-label={t(sending ? "sending" : "send")}
        disabled={!question.trim() || sending || !!liveId}>
        <svg width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor"
          strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M10 16V4m-5 5 5-5 5 5" />
        </svg>
      </button>
    </form>
  </section>;
}
