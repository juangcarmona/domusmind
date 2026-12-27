import { useTranslation } from "react-i18next";
import { agentPortraits } from "../../agents/agentPortraits";
import { AgentActivity } from "./AgentActivity";
import type { ConversationTurn } from "./agentConversationsApi";

export function ChatTurn({ turn, latest, cancel, cancelling }: {
  turn: ConversationTurn;
  latest?: boolean;
  cancel?: () => void;
  cancelling?: boolean;
}) {
  const { t } = useTranslation("agents");
  const { request, text, createdAt } = turn;
  return <div className="chat-turn">
    <article className="chats-message chat-question"><p>{text}</p></article>
    {request.answer ? <article className="chats-message assistant">
      <div>
        {agentPortraits[request.agent] && <img className="chat-sender-portrait" src={agentPortraits[request.agent]} alt="" />}
        <strong>{t(`catalog.${request.agent}.name`, { defaultValue: request.agent })}</strong>
        <time dateTime={createdAt}>{new Date(createdAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time>
      </div>
      <p>{request.answer}</p>
      {request.answeredBy && <small className="chats-provider-disclosure">{request.answeredBy.endpoint}</small>}
    </article> : <p className="chat-turn-status" role={latest ? "status" : undefined}>{t(`status.${request.status}`)}</p>}
    <AgentActivity request={request} />
    {cancel && <div>
      <button className="chats-secondary" type="button" disabled={cancelling} onClick={cancel}>{t("cancel")}</button>
    </div>}
  </div>;
}
