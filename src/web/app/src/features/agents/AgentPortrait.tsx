import { agentPortraits } from "./agentPortraits";
import "./agents.css";

export function AgentPortrait({ name, portrait }: { name: string; portrait?: string | null }) {
  const src = portrait && Object.hasOwn(agentPortraits, portrait) ? agentPortraits[portrait] : undefined;
  return <div className={`agent-portrait${src ? ` agent-portrait--${portrait}` : ""}`} aria-hidden="true">
    {src ? <img src={src} alt="" /> : <span>{name.slice(0, 1).toUpperCase() || "?"}</span>}
  </div>;
}
