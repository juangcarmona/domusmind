import { useState } from "react";
import { Link } from "react-router-dom";
import { agentRequestsApi } from "./agentRequestsApi";
import { useTranslation } from "react-i18next";
import { agentPortraits } from "../../agents/agentPortraits";
import { HomeClassificationReview } from "../homes/HomeClassificationReview";
import { AgentActivity } from "./AgentActivity";
import { ChatAnswer } from "./ChatAnswer";
import type { ConversationTurn } from "./agentConversationsApi";

export function ChatTurn({ turn, agentName, latest, cancel, cancelling, readOnly }: {
  turn: ConversationTurn;
  agentName?: (id: string) => string;
  latest?: boolean;
  readOnly?: boolean;
  cancel?: () => void;
  cancelling?: boolean;
}) {
  const { t } = useTranslation("agents");
  const { text, createdAt } = turn;
  const [decision, setDecision] = useState<ConversationTurn["request"]>();
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  const request = decision?.id === turn.request.id && turn.request.plan?.canConfirm !== false
    ? decision : turn.request;
  const shopping = request.shopping;
  const plan = request.plan;

  async function decide(action: "undo" | "confirm" | "cancel") {
    setBusy(true);
    setFailed(false);
    try {
      if (action === "cancel") setDecision(await agentRequestsApi.cancelPlan(request.id));
      else if (plan) setDecision(await agentRequestsApi.confirmPlan(request.id));
      else setDecision(await agentRequestsApi.decideShopping(request.id, action));
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }
  return <div className="chat-turn">
    <article className="chats-message chat-question"><p>{text}</p></article>
    {request.answer ? <article className="chats-message assistant">
      <div>
        {agentPortraits[request.agent] && <img className="chat-sender-portrait" src={agentPortraits[request.agent]} alt="" />}
        <strong>{agentName?.(request.agent) ?? t(`catalog.${request.agent}.name`, { defaultValue: request.agent })}</strong>
        <time dateTime={createdAt}>{new Date(createdAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time>
      </div>
      {plan ? <section className="chat-answer">
        <p role="status">{t(`plan.${plan.status}`)} {plan.name}</p>
        {plan.date && <p style={{ whiteSpace: "pre-line" }}>{request.answer}</p>}
        {plan.canConfirm && <>
          {plan.notifyGroup && <p>{t("plan.notify")}</p>}
          {plan.groupUnavailable && <p>{t("plan.noGroup")}</p>}
          {!readOnly && <>
            <button className="chats-secondary" type="button" disabled={busy} onClick={() => void decide("confirm")}>
              {t("plan.accept")}
            </button>
            <button className="chats-secondary" type="button" disabled={busy} onClick={() => void decide("cancel")}>
              {t("plan.cancel")}
            </button>
          </>}
        </>}
        {plan.status === "created" && <Link to={`/agenda?date=${plan.date}`}>{t("plan.open")}</Link>}
        {failed && <p role="alert">{t("plan.failed")}</p>}
      </section> : shopping ? <section className="chat-answer">
        <p role="status">{t(`shopping.${shopping.status}`)} {shopping.detail}</p>
        {shopping.listId && <>
          <p style={{ whiteSpace: "pre-line" }}>{request.answer}</p>
          <Link to={`/lists/${shopping.listId}`}>{t("shopping.open")}</Link>
        </>}
        {!readOnly && (shopping.canUndo || shopping.canConfirm) && <button className="chats-secondary" type="button" disabled={busy}
          onClick={() => void decide(shopping.canUndo ? "undo" : "confirm")}>
          {t(shopping.canUndo ? "shopping.undo" : "shopping.accept")}
        </button>}
        {failed && <p role="alert">{t("shopping.failed")}</p>}
      </section> : <ChatAnswer text={request.answer} />}
      {request.answeredBy && <small className="chats-provider-disclosure">{request.answeredBy.endpoint}</small>}
    </article> : <p className="chat-turn-status" role={latest ? "status" : undefined}>{t(`status.${request.status}`)}</p>}
    {!readOnly && request.status === "completed" && (request.agent === "gecko" || request.contributions.some(part => part.agent === "gecko" && part.status === "completed")) &&
      <HomeClassificationReview requestId={request.id} />}
    <AgentActivity request={request} agentName={agentName} />
    {cancel && <div>
      <button className="chats-secondary" type="button" disabled={cancelling} onClick={cancel}>{t("cancel")}</button>
    </div>}
  </div>;
}
