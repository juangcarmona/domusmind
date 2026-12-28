import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import { useTranslation } from "react-i18next";
import { agentConversationsApi, type ConversationSummary } from "./agentConversationsApi";

const PageSize = 100;
const SidebarQuery = "(min-width: 960px)";

function subscribeToSidebarWidth(onChange: () => void) {
  const media = window.matchMedia(SidebarQuery);
  media.addEventListener("change", onChange);
  return () => media.removeEventListener("change", onChange);
}

function hasSidebarWidth() {
  return window.matchMedia(SidebarQuery).matches;
}

type Props = {
  selected?: string;
  childId?: string;
  revision: number;
  disabled: boolean;
  onSelect: (id?: string) => void;
};

export function ConversationHistory({ selected, childId, revision, disabled, onSelect }: Props) {
  const { t } = useTranslation("agents");
  const [conversations, setConversations] = useState<ConversationSummary[]>();
  const [failed, setFailed] = useState(false);
  const [retry, setRetry] = useState(0);
  const [offset, setOffset] = useState(0);
  const [hasMore, setHasMore] = useState(false);
  const [moreStatus, setMoreStatus] = useState<"loading" | "failed">();
  const sidebar = useSyncExternalStore(subscribeToSidebarWidth, hasSidebarWidth) && !childId;
  const listGeneration = useRef(0);
  const details = useRef<HTMLDetailsElement>(null);

  useEffect(() => {
    const controller = new AbortController();
    listGeneration.current += 1;
    void agentConversationsApi.list(controller.signal, 0, childId).then(result => {
      if (!controller.signal.aborted) {
        setConversations(result);
        setFailed(false);
        setOffset(result.length);
        setHasMore(result.length === PageSize);
        setMoreStatus(undefined);
      }
    }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [revision, retry, childId]);

  async function loadMore() {
    if (moreStatus === "loading") return;
    const generation = listGeneration.current;
    setMoreStatus("loading");
    try {
      const result = await agentConversationsApi.list(undefined, offset, childId);
      if (listGeneration.current !== generation) return;
      setConversations(current => {
        const ids = new Set(current?.map(item => item.id));
        return [...current ?? [], ...result.filter(item => !ids.has(item.id))];
      });
      setOffset(offset + result.length);
      setHasMore(result.length === PageSize);
      setMoreStatus(undefined);
    } catch { if (listGeneration.current === generation) setMoreStatus("failed"); }
  }

  function select(id?: string) {
    onSelect(id);
    if (details.current) {
      details.current.open = false;
      details.current.querySelector("summary")?.focus();
    }
  }

  const menu = <div className="chat-history-menu">
    {failed && <p role="alert">{t("conversation.listFailed")}{" "}
      <button type="button" className="chats-secondary" onClick={() => setRetry(value => value + 1)}>
        {t("conversation.retry")}
      </button>
    </p>}
    {!failed && !conversations && <p role="status">{t("conversation.loading")}</p>}
    {!failed && conversations?.length === 0 && <p>{t("conversation.empty")}</p>}
    {!!conversations?.length && <ul>
      {conversations.map(conversation => <li key={conversation.id}>
        <button type="button" aria-current={selected === conversation.id ? "page" : undefined}
          disabled={disabled} onClick={() => select(conversation.id)}>{conversation.title}</button>
      </li>)}
    </ul>}
    {hasMore && <button className="chats-secondary chat-history-more" type="button" disabled={moreStatus === "loading"}
      onClick={() => { void loadMore(); }}>{t("conversation.more")}</button>}
    {moreStatus === "failed" && <p role="alert">{t("conversation.listFailed")}</p>}
  </div>;

  const newConversation = <button className="chats-secondary" type="button" disabled={disabled} onClick={() => select()}>
    {t("conversation.new")}
  </button>;

  return <nav className="chat-history" aria-label={t("conversation.history")}>
    {sidebar ? <>
      {newConversation}
      <div className="chat-history-title">{t("conversation.history")}</div>
      {menu}
    </> : <>
      <details ref={details}>
        <summary>{t("conversation.history")}</summary>
        {menu}
      </details>
      {selected && !childId && newConversation}
    </>}
  </nav>;
}
