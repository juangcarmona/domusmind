import type { AgentOccurrence, AgentTrigger } from "../settings/agents/triggerOperationsApi";
import type { OperatorHome } from "../settings/homes/operatorHomesApi";
import type { Machine } from "../agents/operator/maintenance/maintenanceApi";
import type { SkillReview } from "../agents/skills/skillProposalsApi";

export type NodeState = { id: string; name: string; state: string; freshness: string };
export type TriggerRuns = { trigger: AgentTrigger; runs: AgentOccurrence[] };

/** One thing for the operator, with the place where they can act on it. `subject` is a name, `job` or `skill` a code to translate. */
export type OverviewItem = {
  key: string;
  kind: "recipe" | "skill" | "draft" | "missedRun" | "unverifiedConnection" | "unknownMachine";
  subject?: string;
  job?: string;
  skill?: string;
  detail?: string;
  to: string;
};

/** A plan that found something to change, whose recipe has no approval in force. Only the newest plan of each recipe counts. */
export function waitingRecipes(machines: readonly Machine[]): OverviewItem[] {
  return machines.flatMap(machine => machine.recipes.flatMap(recipe => {
    if (machine.approvals.some(approval => approval.folder === recipe.folder && approval.current)) return [];
    const newest = machine.runs.filter(run => run.folder === recipe.folder)
      .reduce<Machine["runs"][number] | undefined>((last, run) => !last || run.createdAt > last.createdAt ? run : last, undefined);
    if (!newest || newest.applies || newest.outcome !== "Succeeded" || newest.changed === 0) return [];
    return [{ key: newest.id, kind: "recipe" as const, subject: recipe.title, detail: machine.name, to: "/administration/machines" }];
  }));
}

export function unknownMachines(nodes: readonly NodeState[]): OverviewItem[] {
  return nodes.filter(node => node.state !== "Disabled" && node.freshness === "Unknown")
    .map(node => ({ key: node.id, kind: "unknownMachine", subject: node.name, to: "/administration/machines" }));
}

export function waitingSkills(reviews: readonly SkillReview[]): OverviewItem[] {
  return reviews.filter(review => review.state === "WAITING")
    .map(review => ({ key: review.versionId, kind: "skill", skill: review.skill, to: `/administration/agents/${encodeURIComponent(review.skill)}` }));
}

/** What the last run of each automation left: a draft that nobody published, or a run that did not happen. */
export function automationItems(automations: readonly TriggerRuns[]): { waiting: OverviewItem[]; attention: OverviewItem[] } {
  const waiting: OverviewItem[] = [], attention: OverviewItem[] = [];
  for (const { trigger, runs } of automations) {
    const last = runs.reduce<AgentOccurrence | undefined>((newest, run) => !newest || run.dueAt >= newest.dueAt ? run : newest, undefined);
    if (!last) continue;
    const item = { key: last.id, job: trigger.job, detail: last.dueAt, to: "/administration/automations" };
    if (last.status === "did_not_run") attention.push({ ...item, kind: "missedRun" });
    else if (last.draft && last.result === "summarised" && trigger.grants.publication && !["delivered", "claimed"].includes(last.delivery))
      waiting.push({ ...item, kind: "draft" });
  }
  return { waiting, attention };
}

export function unverifiedConnections(homes: readonly OperatorHome[]): OverviewItem[] {
  return homes.filter(home => !home.readState.verified)
    .map(home => ({ key: home.id, kind: "unverifiedConnection", subject: home.name, to: "/administration/connections" }));
}
