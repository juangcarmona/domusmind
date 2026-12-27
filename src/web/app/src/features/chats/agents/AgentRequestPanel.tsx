import { useEffect, useRef, useState, type FormEvent } from "react";
import { useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import owl from "../../agents/portraits/owl.svg";
import beaver from "../../agents/portraits/beaver.svg";
import { listFamilyAgents, type FamilyAgent } from "../../agents/agentsApi";
import { HomeActionOffers } from "../homes/HomeActionOffers";
import { AgentActivity } from "./AgentActivity";
import { ConversationHistory } from "./ConversationHistory";
import { agentRequestsApi } from "./agentRequestsApi";
import { useAgentConversation } from "./useAgentConversation";

const QuestionLimit = 4000;
const portraits: Record<string, string> = { owl, beaver };

export function AgentRequestPanel() {
  const { t } = useTranslation("agents");
  const [params, setParams] = useSearchParams();
  const id = params.get("conversation") || undefined;
  const conversation = useAgentConversation(id);
  const preferred = params.get("agent") ?? conversation.current?.turns.at(-1)?.request.agent ?? "owl";
  const [agents, setAgents] = useState<FamilyAgent[]>();
  const [catalogUnavailable, setCatalogUnavailable] = useState(false);
  const availableAgents = agents?.filter(agent => agent.enabled !== false);
  const agentId = availableAgents?.find(agent => agent.id === preferred)?.id ?? availableAgents?.[0]?.id ?? preferred;
  const agentName = (agent: string) => t(`catalog.${agent}.name`, { defaultValue: agent });
  const [question, setQuestion] = useState("");
  const [historyRevision, setHistoryRevision] = useState(0);
  const [sending, setSending] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [failed, setFailed] = useState(false);
  const messages = useRef<HTMLDivElement>(null);
  const activeLocation = useRef(id);
  const submission = useRef<{ text: string; key: string; agent: string; conversation?: string }>(null);
  const canSend = !!availableAgents?.length && !conversation.loading && !conversation.loadFailed && !conversation.liveId && !sending;
  const lastRequest = conversation.current?.turns.at(-1)?.request.id;

  useEffect(() => { activeLocation.current = id; }, [id]);

  useEffect(() => {
    const controller = new AbortController();
    void listFamilyAgents(controller.signal).then(result => {
      if (!controller.signal.aborted) setAgents(result);
    }).catch(() => { if (!controller.signal.aborted) setCatalogUnavailable(true); });
    return () => controller.abort();
  }, []);

  useEffect(() => {
    const stream = messages.current;
    if (stream) stream.scrollTop = stream.scrollHeight;
  }, [id, lastRequest]);

  function selectConversation(next?: string, replace = false) {
    setFailed(false);
    setParams(previous => {
      const updated = new URLSearchParams(previous);
      if (next) updated.set("conversation", next);
      else updated.delete("conversation");
      if (!replace) updated.delete("agent");
      return updated;
    }, { replace });
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const text = question.trim();
    if (!text || text.length > QuestionLimit || !canSend) return;
    if (submission.current?.text !== text || submission.current.agent !== agentId || submission.current.conversation !== id)
      submission.current = { text, key: crypto.randomUUID(), agent: agentId, conversation: id };
    setSending(true);
    setFailed(false);
    try {
      const receipt = await agentRequestsApi.submit(text, submission.current.key, agentId, false, id);
      if (!receipt.conversationId) throw new Error("Missing conversation ID");
      submission.current = null;
      setHistoryRevision(value => value + 1);
      if (activeLocation.current !== id) return;
      conversation.append(receipt.conversationId, {
        text, createdAt: new Date().toISOString(),
        request: { ...receipt, agent: agentId, documentsConsulted: false, outcomeCode: null, answer: null, answeredBy: null, contributions: [] },
      });
      setQuestion("");
      if (!id) selectConversation(receipt.conversationId, true);
    } catch { if (activeLocation.current === id) setFailed(true); }
    finally { setSending(false); }
  }

  async function cancel() {
    if (!conversation.liveId || cancelling) return;
    setCancelling(true);
    setFailed(false);
    try { await agentRequestsApi.cancel(conversation.liveId); }
    catch { setFailed(true); }
    finally { setCancelling(false); conversation.retryStatus(); }
  }

  return <section className="chats-conversation chats-agent-request" aria-label={t("conversation.title")}>
    <ConversationHistory selected={id} disabled={sending} revision={historyRevision} onSelect={next => {
      setQuestion("");
      selectConversation(next);
    }} />
    <div className="chat-stream" ref={messages}>
      {conversation.loading && <p className="chat-stream-status" role="status">{t("conversation.loading")}</p>}
      {conversation.loadFailed && <p className="chat-stream-status" role="alert">{t("conversation.loadFailed")}{" "}
        <button type="button" className="chats-secondary" onClick={conversation.retryLoad}>{t("conversation.retry")}</button>
      </p>}
      {!id && <div className="chat-empty">
        {portraits[agentId] && <img src={portraits[agentId]} alt="" width="56" height="56" />}
        <h2>{t("chatWith", { agent: agentName(agentId) })}</h2>
      </div>}
      {conversation.current && <div className="chats-messages">
        {conversation.current.hasOlder && <div className="chat-older">
          <button type="button" className="chats-secondary" disabled={conversation.olderStatus === "loading"}
            onClick={() => { void conversation.loadOlder(); }}>{t("conversation.older")}</button>
          {conversation.olderStatus === "failed" && <p role="alert">{t("conversation.loadFailed")}</p>}
        </div>}
        {conversation.current.turns.map(({ request, text, createdAt }) => <div className="chat-turn" key={request.id}>
          <article className="chats-message chat-question"><p>{text}</p></article>
          {request.answer ? <article className="chats-message assistant">
            <div>{portraits[request.agent] && <img className="chat-sender-portrait" src={portraits[request.agent]} alt="" />}
              <strong>{agentName(request.agent)}</strong>
              <time dateTime={createdAt}>{new Date(createdAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time></div>
            <p>{request.answer}</p>
            {request.answeredBy && <small className="chats-provider-disclosure">{request.answeredBy.endpoint}</small>}
          </article> : <p className="chat-turn-status" role={request.id === lastRequest ? "status" : undefined}>{t(`status.${request.status}`)}</p>}
          <AgentActivity request={request} />
          {request.id === conversation.liveId && <div>
            <button className="chats-secondary" type="button" disabled={cancelling} onClick={() => { void cancel(); }}>
              {t("cancel")}
            </button>
          </div>}
        </div>)}
      </div>}
      <HomeActionOffers responseRevision={conversation.responseRevision} />
      {conversation.connectionLost && <div className="chats-alert" role="alert">
        {t("connectionLost")} <button type="button" onClick={conversation.retryStatus}>{t("refresh")}</button>
      </div>}
      {failed && <p className="chats-alert" role="alert">{t("actionFailed")}</p>}
    </div>
    <form className="chats-compose" onSubmit={event => { void submit(event); }}>
      <label className="u-visually-hidden" htmlFor="agent-request-question">{t("question")}</label>
      <textarea id="agent-request-question" value={question} onChange={event => setQuestion(event.target.value)}
        placeholder={t("messageAgent", { agent: agentName(agentId) })} maxLength={QuestionLimit} rows={1} required />
      {agents && agents.length > 0 && <div className="chat-agent-select">
        <label className="u-visually-hidden" htmlFor="chat-agent">{t("selectAgentLabel")}</label>
        <select id="chat-agent" value={agentId} disabled={sending || !!conversation.liveId || !availableAgents?.length} onChange={event => {
          const chosen = event.currentTarget.value;
          setParams(current => { const next = new URLSearchParams(current); next.set("agent", chosen); return next; }, { replace: true });
        }}>
          {agents.map(agent => <option key={agent.id} value={agent.id} disabled={agent.enabled === false}>{agentName(agent.id)}</option>)}
        </select>
      </div>}
      {(catalogUnavailable || availableAgents?.length === 0) && <span className="chat-composer-status" role="status">
        {t(catalogUnavailable ? "directoryFailed" : "agentUnavailable")}
      </span>}
      <button className="chat-send" type="submit" aria-label={t(sending ? "sending" : "send")}
        disabled={!question.trim() || !canSend}>
        <svg width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor"
          strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M10 16V4m-5 5 5-5 5 5" />
        </svg>
      </button>
    </form>
  </section>;
}
