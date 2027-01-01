import { useTranslation as useUiTranslation } from "react-i18next";
import { useEffect, useRef, useState, type FormEvent } from "react";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router-dom";
import { AgentPortrait } from "../AgentPortrait";
import { ChatAgentSelector } from "../../chats/agents/ChatAgentSelector";
import { useChatAgentOptions } from "../../chats/agents/useChatAgentOptions";
import type { ApiError } from "../../../api/request";
import { personalAgentChatApi as api, type PersonalAgentChat } from "./personalAgentChatApi";
import { personalAgentChatMessages } from "./personalAgentChatMessages";
import "../../chats/pages/chats.css";
import "./personalAgentChat.css";

export function PersonalAgentChatPage() {
  const { agentId } = useParams();
  return agentId ? <PrivateChat key={agentId} agentId={agentId} /> : null;
}

function PrivateChat({ agentId }: { agentId: string }) {
  const { t: uiText } = useUiTranslation("common");
  const { i18n } = useTranslation();
  const copy = personalAgentChatMessages(i18n.resolvedLanguage);
  const navigate = useNavigate();
  const [chat, setChat] = useState<PersonalAgentChat>();
  const [readFailed, setReadFailed] = useState(false);
  const [readVersion, setReadVersion] = useState(0);
  const { family, personal } = useChatAgentOptions(readVersion);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<"changed" | "actionFailed">();
  const [text, setText] = useState("");
  const messageAttempt = useRef<{ text: string; id: string; revision: string } | null>(null);
  const refresh = () => setReadVersion(value => value + 1);

  useEffect(() => {
    const controller = new AbortController();
    let next: ReturnType<typeof setTimeout>;
    async function read() {
      try {
        const view = await api.read(agentId, controller.signal);
        if (controller.signal.aborted) return;
        setChat(view);
        setReadFailed(false);
        next = setTimeout(() => { void read(); }, view.turns.some(turn =>
          turn.status === "queued" || turn.status === "claimed") ? 1000 : 10000);
      } catch {
        if (controller.signal.aborted) return;
        setChat(undefined);
        setReadFailed(true);
      }
    }
    void read();
    return () => { controller.abort(); clearTimeout(next); };
  }, [agentId, readVersion]);

  async function change(action: () => Promise<unknown>) {
    if (busy) return;
    setBusy(true);
    setActionError(undefined);
    try {
      await action();
    } catch (error) {
      const status = (error as ApiError).status;
      if (status === 401 || status === 403 || status === 404) setChat(undefined);
      setActionError(status === 409 ? "changed" : "actionFailed");
    } finally {
      refresh();
      setBusy(false);
    }
  }

  function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const question = text.trim();
    if (!chat?.canSend || !question || busy) return;
    const id = messageAttempt.current?.text === question && messageAttempt.current.revision === chat.revision
      ? messageAttempt.current.id : crypto.randomUUID();
    messageAttempt.current = { text: question, id, revision: chat.revision };
    void change(async () => {
      await api.send(agentId, question, id, chat.revision);
      messageAttempt.current = null;
      setText("");
    });
  }

  const canReadMail = chat?.tools?.includes("search_gmail") === true;

  return <div className="chats-page personal-agent-chat">
    <header className="chats-header">
      <Link to="/chats">{uiText("literal.chats")}</Link>
      <div className="personal-agent-portrait-row">
        {chat && <AgentPortrait name={chat.name} portrait={chat.portrait} />}
        <h1>{chat?.name ?? copy.title}</h1>
      </div>
      {chat && <ChatAgentSelector family={family}
        personal={chat.canSend ? personal : personal.filter(option => option.id !== agentId)}
        selected={{ personalId: agentId, portrait: chat.portrait }} disabled={busy}
        onFamilySelect={chosen => navigate(`/chats?agent=${encodeURIComponent(chosen)}`)} />}
    </header>
    {readFailed ? <p role="alert">{copy.readFailed} <button type="button" onClick={refresh}>{copy.reload}</button></p>
      : !chat ? <p role="status">{copy.loading}</p>
      : <>
        <section className="personal-agent-chat-info" aria-label={copy.title}>
          <div>
            <p>{chat.purpose}</p>
            <small>{copy.state[chat.state]}</small>
          </div>
          {chat.disclosedToManagers && <p>{copy.shared}</p>}
          {chat.canConfirm && <div>
            <p>{canReadMail ? copy.mailScope : chat.tools?.includes("read_agenda") ? copy.agendaScope : copy.scope}</p>
            <button type="button" className="c-button" disabled={busy}
              onClick={() => { void change(() => api.confirm(agentId, chat.revision)); }}>{copy.confirm}</button>
          </div>}
          {chat.canSetAvailability && <button type="button" className="chats-secondary" disabled={busy}
            onClick={() => { void change(() => api.availability(agentId, chat.revision, chat.state === "paused")); }}>
            {chat.state === "paused" ? copy.resume : copy.pause}
          </button>}
          {chat.state === "running" && !chat.canSend && <p>{copy.readOnly}</p>}
        </section>
        <section className="chats-conversation" aria-label={copy.title}>
          <div className="chats-messages" role="log">
            {chat.canSend && !chat.turns.length && <p>{copy.empty}</p>}
            {chat.turns.map(turn => <article className="chats-message" key={turn.id}>
              <strong>{copy.you}</strong>
              <p>{turn.question}</p>
              {turn.answer ? <><strong>{chat.name}</strong>{canReadMail ? <GmailAnswer text={turn.answer} /> : <p>{turn.answer}</p>}</>
                : <small>{copy.status[turn.status]}</small>}
            </article>)}
          </div>
          {actionError && <p role="alert">{copy[actionError]}</p>}
          {chat.canSend && <form className="personal-agent-composer" onSubmit={send}>
            <textarea required maxLength={4000} rows={2} placeholder={copy.ask} aria-label={copy.ask}
              value={text} readOnly={busy} onChange={event => {
                if (event.target.value.trim() !== text.trim()) messageAttempt.current = null;
                setText(event.target.value);
              }} />
            <button type="submit" className="c-button" disabled={busy || !text.trim()}>{copy.send}</button>
          </form>}
        </section>
      </>}
  </div>;
}


function GmailAnswer({ text }: { text: string }) {
  return (
    <ReactMarkdown remarkPlugins={[remarkGfm]} disallowedElements={["img"]}
      urlTransform={value => {
        if (!URL.canParse(value)) return "";
        const url = new URL(value);
        return url.origin === "https://mail.google.com" && !url.username && !url.password ? url.href : "";
      }}
      components={{ a: ({ href, children }) => href
        ? <a href={href} target="_blank" rel="noopener noreferrer">{children}</a>
        : <>{children}</> }}>
      {text}
    </ReactMarkdown>
  );
}
