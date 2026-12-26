import { useEffect, useState } from "react";
import { useAppSelector } from "../../../store/hooks";
import { chatsApi, type ChatMessage, type ChatThread } from "../../../api/chatsApi";
import { AgentRequestPanel } from "../agents/AgentRequestPanel";
import "./chats.css";

export function ChatsPage() {
  const familyId = useAppSelector((s) => s.household.family?.familyId);
  const member = useAppSelector((s) => s.household.members.find(row => row.isCurrentUser));
  return <main className="chats-page">
    <h1>Chats</h1>
    {familyId && member?.role === "Adult" && <AgentRequestPanel key={member.memberId} />}
    <h2>Conversation archive</h2>
    {familyId && <ArchivedThreads key={familyId} familyId={familyId} />}
  </main>;
}

function ArchivedThreads({ familyId }: { familyId: string }) {
  const [threads, setThreads] = useState<ChatThread[]>();
  const [active, setActive] = useState<ChatThread>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    void chatsApi.list(familyId).then(items => { if (current) setThreads(items); })
      .catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [familyId]);

  if (failed) return <p role="alert">Could not load archived conversations.</p>;
  if (!threads) return <p role="status">Loading conversations…</p>;
  if (!threads.length) return <p>No archived conversations.</p>;
  return <div className="chats-layout">
    <aside className="chats-list" aria-label="Archived conversations">
      {threads.map(thread => <button type="button" className={thread === active ? "chats-thread active" : "chats-thread"}
        key={thread.chatThreadId} onClick={() => setActive(thread)}>
        <strong>{thread.title}</strong><small>{thread.kind === "Private" ? "Private group" : "Household"}</small>
      </button>)}
    </aside>
    {active && <ArchivedMessages key={active.chatThreadId} thread={active} />}
  </div>;
}

function ArchivedMessages({ thread }: { thread: ChatThread }) {
  const [messages, setMessages] = useState<ChatMessage[]>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    void chatsApi.messages(thread.chatThreadId).then(items => { if (current) setMessages(items); })
      .catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [thread.chatThreadId]);

  return <section className="chats-conversation" aria-label="Selected conversation">
    <header><h2>{thread.title}</h2></header>
    {failed ? <p role="alert">Could not load archived messages.</p> : !messages ? <p role="status">Loading messages…</p> :
      <div className="chats-messages">
        {!messages.length && <p>No archived messages.</p>}
        {messages.map(message => <article className="chats-message" key={message.chatMessageId} id={message.chatMessageId}>
          <div><strong>{message.authorName}</strong><time dateTime={message.createdAtUtc}>{new Date(message.createdAtUtc).toLocaleString()}</time></div>
          <p>{message.text}</p>
          {message.providerName && <small>{message.providerName} ({message.providerHosting}){message.fallbackOccurred ? " after fallback" : ""}</small>}
        </article>)}
      </div>}
  </section>;
}
