import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { chatsApi, type ChatMessage, type ChatThread } from "../../../api/chatsApi";
import { ManagedConversations } from "../agents/ManagedConversations";
import { HomeCameras } from "../homes/HomeCameras";
import { AgentRequestPanel } from "../agents/AgentRequestPanel";
import { RememberedHomeReferences } from "../homes/RememberedHomeReferences";
import "./chats.css";

export function ChatsPage() {
  const familyId = useAppSelector((s) => s.household.family?.familyId);
  const members = useAppSelector((s) => s.household.members);
  const member = members.find(row => row.isCurrentUser);
  const children = member?.isManager ? members.filter(row => row.role === "Child" && row.hasAccount) : [];
  const { t } = useTranslation("agents");
  const frame = useRef<HTMLDivElement>(null);
  const [params, setParams] = useSearchParams();
  const [view, setView] = useState<"chat" | "notices" | "cameras" | "managed">("chat");

  useEffect(() => {
    const element = frame.current;
    const viewport = window.visualViewport;
    if (!element || !viewport) return;
    function fit() {
      if (element && viewport) {
        const height = viewport.height + viewport.offsetTop - element.getBoundingClientRect().top;
        element.style.setProperty("--chat-available-height", `${Math.max(height, 0)}px`);
      }
    }
    fit();
    viewport.addEventListener("resize", fit);
    viewport.addEventListener("scroll", fit);
    return () => {
      viewport.removeEventListener("resize", fit);
      viewport.removeEventListener("scroll", fit);
    };
  }, []);

  const canAsk = familyId && (member?.role === "Adult" || member?.role === "Child");
  const showRemembered = !!canAsk && params.get("remembered") === "1";
  const showNotices = !showRemembered && (view === "notices" || (!!member && !canAsk));

  function toggleRemembered() {
    setView("chat");
    setParams(previous => {
      const updated = new URLSearchParams(previous);
      if (showRemembered) updated.delete("remembered");
      else updated.set("remembered", "1");
      return updated;
    });
  }

  return <div ref={frame} className={`chats-page chats-page--${showRemembered ? "remembered" : view}`}>
    <header className="chats-header">
      <h1>Chats</h1>
      <div className="chats-header-actions">
        <Link to="/agents/owl">{t("directory")}</Link>
        {canAsk && <button className="chats-secondary" type="button" aria-pressed={showRemembered}
          onClick={toggleRemembered}>{t(showRemembered ? "backToChat" : "homeReferences.title")}</button>}
        {!showRemembered && familyId && <button className="chats-secondary chats-notice-toggle" type="button" aria-controls="chat-notices"
          aria-pressed={view === "notices"} onClick={() => setView(value => value === "notices" ? "chat" : "notices")}>
          {t(view === "notices" ? "backToChat" : "notices")}
        </button>}
        {!showRemembered && children.length > 0 && <button className="chats-secondary chat-manager-toggle" type="button"
          aria-pressed={view === "managed"} onClick={() => setView(value => value === "managed" ? "chat" : "managed")}>
          {t(view === "managed" ? "backToChat" : "conversation.childChats")}
        </button>}
        {!showRemembered && familyId && member && <button className="chats-secondary chat-camera-toggle" type="button"
          aria-pressed={view === "cameras"} onClick={() => setView(value => value === "cameras" ? "chat" : "cameras")}>
          {t(view === "cameras" ? "backToChat" : "camera.title")}
        </button>}
      </div>
    </header>
    {canAsk && <AgentRequestPanel key={`${member.memberId}:${member.role}`} child={member.role === "Child"} />}
    {showRemembered && <RememberedHomeReferences key={member.memberId} />}
    {!showRemembered && view === "managed" && children.length > 0 && <ManagedConversations key={familyId} children={children} />}
    {!showRemembered && view === "cameras" && familyId && member && <HomeCameras key={familyId} familyId={familyId} />}
    {familyId && <div className="chat-notices" id="chat-notices" hidden={!showNotices}>
      {showNotices && <Notices key={familyId} familyId={familyId} />}
    </div>}
  </div>;
}

function Notices({ familyId }: { familyId: string }) {
  const { t } = useTranslation("agents");
  const [notice, setNotice] = useState<ChatThread | null>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    void chatsApi.list(familyId).then(threads => {
      if (current) setNotice(threads.find(thread => thread.kind === "Notices") ?? null);
    }).catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [familyId]);

  if (notice) return <NoticeMessages key={notice.chatThreadId} thread={notice} title={t("notices")} />;
  if (!failed && notice === undefined) return null;
  return <section className="chats-conversation chat-notices-empty" aria-label={t("notices")}>
    <p role={failed ? "alert" : undefined}>{t(failed ? "noticesFailed" : "noNotices")}</p>
  </section>;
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
        {!messages.length && <p>{t("noNotices")}</p>}
        {messages.map(message => <article className="chats-message" key={message.chatMessageId} id={message.chatMessageId}>
          <div><strong>{message.authorName}</strong><time dateTime={message.createdAtUtc}>{new Date(message.createdAtUtc).toLocaleString()}</time></div>
          <p>{message.text}</p>
          {message.providerName && <small>{message.providerName} ({message.providerHosting}){message.fallbackOccurred ? " after fallback" : ""}</small>}
        </article>)}
      </div>}
  </section>;
}
