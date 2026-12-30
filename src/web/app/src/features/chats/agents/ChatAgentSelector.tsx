import { useId } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AgentPortrait } from "../../agents/AgentPortrait";
import type { FamilyAgent } from "../../agents/agentsApi";
import { personalAgentDraftMessages } from "../../agents/personal/personalAgentDraftMessages";
import type { PersonalAgentChatOption } from "../../agents/personal/personalAgentChatApi";

type Selection = { familyId: string } | { personalId: string; portrait?: string | null };

type Props = {
  family?: FamilyAgent[];
  personal: PersonalAgentChatOption[];
  selected: Selection;
  disabled?: boolean;
  onFamilySelect: (id: string) => void;
};

const personalValue = (id: string) => `personal:${id}`;

export function ChatAgentSelector({ family = [], personal, selected, disabled, onFamilySelect }: Props) {
  const { t, i18n } = useTranslation("agents");
  const navigate = useNavigate();
  const id = useId();
  if (!family.length && !personal.length) return null;
  const selectedFamily = "familyId" in selected ? family.find(agent => agent.id === selected.familyId) : undefined;
  const selectedPersonal = "personalId" in selected ? personal.find(agent => agent.id === selected.personalId) : undefined;
  const value = selectedFamily?.id ?? (selectedPersonal ? personalValue(selectedPersonal.id) : "");
  const portrait = selectedFamily?.id ?? ("portrait" in selected ? selected.portrait : undefined);
  const familyName = (agent: FamilyAgent) => agent.displayName ?? t(`catalog.${agent.id}.name`, { defaultValue: agent.id });
  const agentName = selectedFamily ? familyName(selectedFamily) : selectedPersonal?.name;

  return <div className="chat-agent-select">
    <label className="u-visually-hidden" htmlFor={id}>{t("selectAgentLabel")}</label>
    {agentName && <AgentPortrait name={agentName} portrait={portrait} />}
    <select id={id} value={value}
      disabled={disabled || (!personal.length && family.every(agent => agent.enabled === false))}
      onChange={event => {
        const chosen = event.currentTarget.value;
        const ownAgent = personal.find(agent => personalValue(agent.id) === chosen);
        if (ownAgent) navigate(`/chats/personal/${encodeURIComponent(ownAgent.id)}`);
        else if (family.some(agent => agent.id === chosen && agent.enabled !== false)) onFamilySelect(chosen);
      }}>
      {!value && <option value="" disabled>{t("selectAgentLabel")}</option>}
      {family.length > 0 && <optgroup label={t("familyAgents")}>
        {family.map(agent => <option key={agent.id} value={agent.id} disabled={agent.enabled === false}>
          {familyName(agent)}
        </option>)}
      </optgroup>}
      {personal.length > 0 && <optgroup label={personalAgentDraftMessages(i18n.resolvedLanguage).title}>
        {personal.map(agent => <option key={personalValue(agent.id)} value={personalValue(agent.id)}>{agent.name}</option>)}
      </optgroup>}
    </select>
  </div>;
}
