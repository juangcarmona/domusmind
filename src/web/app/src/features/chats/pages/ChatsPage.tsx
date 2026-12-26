import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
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
    {familyId && <Notices key={familyId} familyId={familyId} />}
  </main>;
}

function Notices({ familyId }: { familyId: string }) {
  const { t } = useTranslation("agents");
  const [notice, setNotice] = useState<ChatThread>();

  useEffect(() => {
    let current = true;
    void chatsApi.list(familyId).then(threads => {
      if (current) setNotice(threads.find(thread => thread.kind === "Notices"));
    }).catch(() => { if (current) setNotice(undefined); });
    return () => { current = false; };
  }, [familyId]);

  return notice && <NoticeMessages key={notice.chatThreadId} thread={notice} title={t("notices")} />;
}

function NoticeMessages({ thread, title }: { thread: ChatThread; title: string }) {
  const { t } = useTranslation("agents");
  const [messages, setMessages] = useState<ChatMessage[]>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    void chatsApi.messages(thread.chatThreadId).then(items => { if (current) setMessages(items); })
      .catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [thread.chatThreadId]);

  return <section className="chats-conversation" aria-label={title}>
    <header><h2>{title}</h2></header>
    {failed ? <p role="alert">{t("noticesFailed")}</p> : !messages ? <p role="status">{t("loadingNotices")}</p> :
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
