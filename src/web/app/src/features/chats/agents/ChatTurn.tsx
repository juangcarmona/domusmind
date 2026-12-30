import { useTranslation } from "react-i18next";
import { agentPortraits } from "../../agents/agentPortraits";
import { HomeClassificationReview } from "../homes/HomeClassificationReview";
import { AgentActivity } from "./AgentActivity";
import { ChatAnswer } from "./ChatAnswer";
import type { ConversationTurn } from "./agentConversationsApi";

export function ChatTurn({ turn, agentName, latest, cancel, cancelling }: {
  turn: ConversationTurn;
  agentName?: (id: string) => string;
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
        <strong>{agentName?.(request.agent) ?? t(`catalog.${request.agent}.name`, { defaultValue: request.agent })}</strong>
        <time dateTime={createdAt}>{new Date(createdAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time>
      </div>
      <ChatAnswer text={request.answer} />
      {request.answeredBy && <small className="chats-provider-disclosure">{request.answeredBy.endpoint}</small>}
    </article> : <p className="chat-turn-status" role={latest ? "status" : undefined}>{t(`status.${request.status}`)}</p>}
    {request.status === "completed" && (request.agent === "gecko" || request.contributions.some(part => part.agent === "gecko" && part.status === "completed")) &&
      <HomeClassificationReview requestId={request.id} />}
    <AgentActivity request={request} agentName={agentName} />
    {cancel && <div>
      <button className="chats-secondary" type="button" disabled={cancelling} onClick={cancel}>{t("cancel")}</button>
    </div>}
  </div>;
}
