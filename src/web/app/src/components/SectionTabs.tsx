import { NavLink } from "react-router-dom";
import "./SectionTabs.css";

export type SectionTab = { to: string; label: string; end?: boolean };

/** Links between the sections of one surface. */
export function SectionTabs({ label, tabs }: { label: string; tabs: readonly SectionTab[] }) {
  return <nav className="section-tabs" aria-label={label}>
    {tabs.map(tab => <NavLink key={tab.to} to={tab.to} end={tab.end}>{tab.label}</NavLink>)}
  </nav>;
}
