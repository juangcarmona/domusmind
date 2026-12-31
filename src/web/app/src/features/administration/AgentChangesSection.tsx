import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AgentPortrait } from "../agents/AgentPortrait";
import { listFamilyAgents, type FamilyAgent } from "../agents/agentsApi";
import { AgentSkillProposals } from "../agents/skills/AgentSkillProposals";
import "../agents/agents.css";

/** Proposed versions of the skill of each family agent. */
export function AgentChangesSection() {
  const { t } = useTranslation("agents");
  const { agentId } = useParams();
  const [roster, setRoster] = useState<FamilyAgent[]>();
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void listFamilyAgents(controller.signal).then(agents => {
      if (controller.signal.aborted) return;
      setRoster(agents);
      setFailed(false);
    }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [attempt]);

  const name = (agent: FamilyAgent) => agent.displayName ?? t(`catalog.${agent.id}.name`, { defaultValue: agent.id });
  const selected = agentId ? roster?.find(agent => agent.id === agentId) : roster?.[0];

  if (failed) return <div role="alert">
    <p>{t("directoryFailed")}</p>
    <button type="button" className="c-button c-button--ghost" onClick={() => setAttempt(value => value + 1)}>{t("refresh")}</button>
  </div>;
  if (!roster) return <p role="status">{t("loadingAgents")}</p>;
  if (!roster.length) return <p>{t("noAgents")}</p>;

  return <div className="agents-page"><div className="agents-layout">
    <nav className="agents-roster" aria-label={t("familyAgents")}>
      {roster.map(agent => <Link className="agent-entry" key={agent.id} to={`/administration/agents/${encodeURIComponent(agent.id)}`}
        aria-current={selected?.id === agent.id ? "page" : undefined}>
        <AgentPortrait name={name(agent)} portrait={agent.id} />
        <span><strong>{name(agent)}</strong></span>
      </Link>)}
    </nav>
    {selected ? <article className="agent-detail">
      <div className="agent-detail-body">
        <h2>{name(selected)}</h2>
        <AgentSkillProposals key={selected.id} skill={selected.id} agentName={name(selected)} />
      </div>
    </article> : <p>{t("agentUnavailable")}</p>}
  </div></div>;
}
