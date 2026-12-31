import { useEffect, useState } from "react";
import { request } from "../../api/request";
import { maintenanceApi } from "../agents/operator/maintenance/maintenanceApi";
import { skillProposalsApi } from "../agents/skills/skillProposalsApi";
import { triggerOperationsApi } from "../settings/agents/triggerOperationsApi";
import { operatorHomesApi } from "../settings/homes/operatorHomesApi";
import { automationItems, unknownMachines, unverifiedConnections, waitingRecipes, waitingSkills,
  type NodeState, type OverviewItem } from "./overview";

export type OverviewSource = "machines" | "automations" | "agentChanges" | "connections";
export type Overview = { waiting: OverviewItem[]; attention: OverviewItem[]; unread: OverviewSource[] };
type Part = { waiting?: OverviewItem[]; attention?: OverviewItem[] };

const sources: Record<OverviewSource, (signal: AbortSignal) => Promise<Part>> = {
  async machines(signal) {
    const [machines, { nodes }] = await Promise.all([
      maintenanceApi.machines(signal), request<{ nodes: NodeState[] }>("/api/operation/nodes", { signal }),
    ]);
    return { waiting: waitingRecipes(machines), attention: unknownMachines(nodes) };
  },
  async automations(signal) {
    const triggers = await triggerOperationsApi.triggers(signal);
    return automationItems(await Promise.all(triggers.map(async trigger =>
      ({ trigger, runs: await triggerOperationsApi.occurrences(trigger.id, signal) }))));
  },
  /** A notice stays after the decision, so the state of each version says whether it still waits. */
  async agentChanges(signal) {
    const notices = (await skillProposalsApi.listNotices(signal)).filter(notice => notice.kind === "skill_waiting");
    const versions = [...new Map(notices.map(notice => [notice.versionId, notice])).values()];
    return { waiting: waitingSkills(await Promise.all(versions.map(notice =>
      skillProposalsApi.review(notice.versionId, notice.digest, signal)))) };
  },
  async connections(signal) {
    return { attention: unverifiedConnections(await operatorHomesApi.list(signal)) };
  },
};

/** Reads each source on its own: one that fails is named, and never counts as healthy. */
export function useOverview(names: readonly OverviewSource[]): Overview | undefined {
  const [overview, setOverview] = useState<Overview>();
  const wanted = names.join(",");
  useEffect(() => {
    const controller = new AbortController();
    const chosen = wanted.split(",").filter(Boolean) as OverviewSource[];
    void Promise.allSettled(chosen.map(name => sources[name](controller.signal))).then(results => {
      if (controller.signal.aborted) return;
      const parts = results.flatMap(result => result.status === "fulfilled" ? [result.value] : []);
      setOverview({
        waiting: parts.flatMap(part => part.waiting ?? []),
        attention: parts.flatMap(part => part.attention ?? []),
        unread: chosen.filter((_, index) => results[index].status === "rejected"),
      });
    });
    return () => controller.abort();
  }, [wanted]);
  return overview;
}
