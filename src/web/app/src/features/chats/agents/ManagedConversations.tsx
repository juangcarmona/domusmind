import { useState } from "react";
import { useTranslation } from "react-i18next";
import { ChatTurn } from "./ChatTurn";
import { ConversationHistory } from "./ConversationHistory";
import { useAgentConversation } from "./useAgentConversation";

type Member = { memberId: string; name: string; preferredName?: string | null };

export function ManagedConversations({ children }: { children: Member[] }) {
  const { t } = useTranslation("agents");
  const [child, setChild] = useState("");
  return <section className="chat-oversight" aria-labelledby="child-chats-title">
    <h2 id="child-chats-title">{t("conversation.childChats")}</h2>
    <p>{t("conversation.managerReadOnly")}</p>
    <div className="chat-camera-selection">
      <label htmlFor="chat-child-member">{t("conversation.chooseChild")}</label>
      <select id="chat-child-member" value={child} onChange={event => setChild(event.target.value)}>
        <option value="">{t("conversation.childPlaceholder")}</option>
        {children.map(member => <option value={member.memberId} key={member.memberId}>{member.preferredName || member.name}</option>)}
      </select>
    </div>
    {child && <ChildHistory key={child} childId={child} />}
  </section>;
}

function ChildHistory({ childId }: { childId: string }) {
  const { t } = useTranslation("agents");
  const [id, setId] = useState<string>();
  const conversation = useAgentConversation(id, childId);
  return <>
    <ConversationHistory childId={childId} selected={id} disabled={false} revision={0} onSelect={setId} />
    {conversation.loading && <p role="status">{t("conversation.loading")}</p>}
    {conversation.loadFailed && <p role="alert">{t("conversation.loadFailed")}{" "}
      <button type="button" className="chats-secondary" onClick={conversation.retryLoad}>{t("conversation.retry")}</button>
    </p>}
    {conversation.current && <div className="chats-messages">
      {conversation.current.hasOlder && <div className="chat-older">
        <button type="button" className="chats-secondary" disabled={conversation.olderStatus === "loading"}
          onClick={() => { void conversation.loadOlder(); }}>{t("conversation.older")}</button>
        {conversation.olderStatus === "failed" && <p role="alert">{t("conversation.loadFailed")}</p>}
      </div>}
      {conversation.current.turns.map(turn => <ChatTurn key={turn.request.id} turn={turn} readOnly />)}
    </div>}
  </>;
}
