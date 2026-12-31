import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { listFamilyAgents, type FamilyAgent } from "./agentsApi";
import { AgentOperationsSection } from "../settings/agents/AgentOperationsSection";
import { AgentSkillProposals } from "./skills/AgentSkillProposals";
import { AgentPortrait } from "./AgentPortrait";
import { PersonalAgentDraftsPanel } from "./personal/PersonalAgentDraftsPanel";
import { personalAgentDraftMessages } from "./personal/personalAgentDraftMessages";
import { FamilyAgentNameEditor } from "./FamilyAgentNameEditor";
import { ChatSections } from "../chats/ChatSections";
import "./agents.css";
import { OperatorSuricataLink } from "./operator/OperatorSuricataLink";

export function AgentsPage() {
  const { t, i18n } = useTranslation("agents");
  const { agentId } = useParams();
  const [roster, setRoster] = useState<FamilyAgent[]>();
  const [failure, setFailure] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void listFamilyAgents(controller.signal).then(agents => {
      if (!controller.signal.aborted) setRoster(agents);
    }).catch(() => { if (!controller.signal.aborted) setFailure(true); });
    return () => controller.abort();
  }, [attempt]);

  const selected = agentId ? roster?.find(agent => agent.id === agentId) : roster?.[0];
  const typeName = (id: string) => t(`catalog.${id}.name`, { defaultValue: id });
  const name = (id: string) => roster?.find(agent => agent.id === id)?.displayName ?? typeName(id);

  return <div className="agents-page page-wrap">
    <header className="agents-page-header">
      <h1 className="page-title">Chats</h1>
      <ChatSections />
      {agentId === "automations" || agentId === "personal" ? <Link to="/agents">{t("backToAgents")}</Link>
        : <nav className="agents-page-links">
          <OperatorSuricataLink />
          <Link to="/agents/personal">{personalAgentDraftMessages(i18n.resolvedLanguage).title}</Link>
          <Link to="/agents/automations">{t("automations")}</Link>
        </nav>}
    </header>
    {agentId === "automations" ? <AgentOperationsSection /> : agentId === "personal" ? <PersonalAgentDraftsPanel /> : <>
      {failure ? <div role="alert">
        <p>{t("directoryFailed")}</p>
        <button type="button" onClick={() => { setFailure(false); setAttempt(value => value + 1); }}>{t("refresh")}</button>
      </div> : !roster ? <p role="status">{t("loadingAgents")}</p>
        : roster.length === 0 ? <p>{t("noAgents")}</p>
        : <div className="agents-layout">
          <nav className="agents-roster" aria-label={t("familyAgents")}>
            {roster.map(agent => <Link className="agent-entry" key={agent.id} to={`/agents/${encodeURIComponent(agent.id)}`}
              aria-current={selected?.id === agent.id ? "page" : undefined}>
              <AgentPortrait name={name(agent.id)} portrait={agent.id} />
              <span><strong>{name(agent.id)}</strong><small>{t(`catalog.${agent.id}.role`, { defaultValue: t("familyAgent") })}</small></span>
            </Link>)}
          </nav>
          {selected ? <article className="agent-detail">
            <header className="agent-detail-header">
              <AgentPortrait name={name(selected.id)} portrait={selected.id} />
              <div>
                <h2>{name(selected.id)}</h2>
                <p>{t(`catalog.${selected.id}.description`, { defaultValue: t("familyAgent") })}</p>
                {selected.enabled === false ? <span className="agent-status">{t("agentStopped")}</span>
                  : <Link className="agent-chat-link" to={`/chats?agent=${encodeURIComponent(selected.id)}`}>
                    {t("chatWith", { agent: name(selected.id) })}
                  </Link>}
              </div>
            </header>
            <div className="agent-detail-body">
              {selected.canRename && <FamilyAgentNameEditor key={selected.id} id={selected.id} name={selected.displayName}
                typeName={typeName(selected.id)} onSaved={displayName =>
                  setRoster(current => current?.map(agent => agent.id === selected.id ? { ...agent, displayName } : agent))} />}
              <AgentSkillProposals key={selected.id} skill={selected.id} agentName={name(selected.id)} />
              <section>
                <h3>{t("capabilities")}</h3>
                <ul>{selected.tools.map(tool => <li key={tool}>{t(`tools.${tool}`, { defaultValue: tool })}</li>)}</ul>
              </section>
              {selected.delegates.length > 0 && <section>
                <h3>{t("delegates")}</h3>
                {selected.delegates.map(id => <Link key={id} to={`/agents/${encodeURIComponent(id)}`}>{name(id)}</Link>)}
              </section>}
            </div>
          </article> : agentId ? <section className="agent-detail agent-directory-empty">
            <h2>{t("agentUnavailable")}</h2><Link to="/agents">{t("familyAgents")}</Link>
          </section> : null}
        </div>}
    </>}
  </div>;
}
