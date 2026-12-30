import { useTranslation } from "react-i18next";
import type { AgentRequest } from "./agentRequestsApi";

export function AgentActivity({ request, agentName }: { request: AgentRequest; agentName?: (id: string) => string }) {
  const { t } = useTranslation("agents");
  const name = agentName ?? ((id: string) => t(`catalog.${id}.name`, { defaultValue: id }));

  return <details className="chat-activity" open={request.contributions.length > 0 && !request.answer || undefined}>
    <summary>{t("activity")}</summary>
    <ol>
      <li><strong>{name(request.agent)}</strong> · {t(`status.${request.status}`)}</li>
      {request.contributions.map(part => <li key={JSON.stringify([part.agent, part.part])}>
        <strong>{t("delegatedTo", { agent: name(part.agent) })}</strong>
        <span> · {t(`contribution.${part.status}`, { defaultValue: part.status })}</span>
        {part.part && <p>{part.part}</p>}
      </li>)}
      {request.documentsConsulted && <li>{t("documentsConsulted")}</li>}
    </ol>
  </details>;
}
