import { describe, expect, it } from "vitest";
import type { Machine, Run } from "../agents/operator/maintenance/maintenanceApi";
import type { AgentOccurrence, AgentTrigger } from "../settings/agents/triggerOperationsApi";
import type { OperatorHome } from "../settings/homes/operatorHomesApi";
import type { SkillReview } from "../agents/skills/skillProposalsApi";
import { automationItems, unknownMachines, unverifiedConnections, waitingRecipes, waitingSkills } from "./overview";

const plan = (change: Partial<Run> = {}): Run => ({ id: "plan", approvalId: null, folder: "clean", applies: false, scheduled: false,
  createdAt: "2027-01-15T09:00:00Z", completedAt: "2027-01-15T09:00:20Z", outcome: "Succeeded", reason: null, changed: 3, kept: 0, failed: 0, ...change });
const approval = { id: "a", folder: "clean", name: "clean", version: "1", title: "Clean", maximumChanges: 3, current: true, runAt: null, timeZoneId: null,
  nextRunAt: null, approvedAt: "2027-01-15T09:01:00Z", stopped: false };
const machine = (change: Partial<Machine> = {}): Machine => ({ nodeId: "n", name: "node-a", state: "Enabled", lastSeenAt: null, granted: true, asked: false,
  listedAt: null, recipes: [{ folder: "clean", name: "clean", version: "1", title: "Clean", notes: null, maximumChanges: 3, allowed: true }],
  approvals: [], runs: [plan()], ...change });
const trigger = (publication = true) => ({ id: "t", job: "summary", grants: { source: true, execution: true, publication } }) as AgentTrigger;
const run = (change: Partial<AgentOccurrence>) => ({ id: "r", dueAt: "2027-01-15T07:00:00Z", status: "completed", delivery: "none", draft: null,
  result: null, ...change }) as AgentOccurrence;

describe("the overview of Administration", () => {
  it("shows a plan that found changes until its recipe is approved", () => {
    expect(waitingRecipes([machine()])).toMatchObject([{ kind: "recipe", subject: "Clean", detail: "node-a" }]);
    expect(waitingRecipes([machine({ approvals: [approval] })])).toEqual([]);
    expect(waitingRecipes([machine({ approvals: [{ ...approval, current: false }] })])).toHaveLength(1);
  });

  it("looks only at the newest plan of a recipe", () => {
    const later = plan({ id: "later", createdAt: "2027-01-16T09:00:00Z", changed: 0 });
    expect(waitingRecipes([machine({ runs: [later, plan()] })])).toEqual([]);
    expect(waitingRecipes([machine({ runs: [plan({ completedAt: null, outcome: null })] })])).toEqual([]);
  });

  it("shows a version that waits, and not one already decided", () => {
    const review = (state: string) => ({ versionId: state, skill: "owl", state }) as SkillReview;
    expect(waitingSkills([review("WAITING"), review("ACTIVE")])).toMatchObject([{ key: "WAITING", skill: "owl", to: "/administration/agents/owl" }]);
  });

  it("shows the last run of an automation when it did not happen, until a later one works", () => {
    const missed = run({ id: "missed", status: "did_not_run" });
    expect(automationItems([{ trigger: trigger(), runs: [missed] }]).attention).toMatchObject([{ key: "missed", kind: "missedRun" }]);
    expect(automationItems([{ trigger: trigger(), runs: [missed, run({ id: "next", dueAt: "2027-01-16T07:00:00Z" })] }]).attention).toEqual([]);
  });

  it("shows a draft only when it can be published and was not", () => {
    const draft = { draft: "text", result: "summarised" };
    const waiting = (change: Partial<AgentOccurrence>, publication = true) =>
      automationItems([{ trigger: trigger(publication), runs: [run({ ...draft, ...change })] }]).waiting;
    expect(waiting({})).toMatchObject([{ kind: "draft", job: "summary" }]);
    expect(waiting({ delivery: "delivered" })).toEqual([]);
    expect(waiting({}, false)).toEqual([]);
  });

  it("shows machines of unknown state and connections that are not verified", () => {
    const node = { id: "n", name: "node-a", state: "Enabled", freshness: "Unknown" };
    expect(unknownMachines([node, { ...node, freshness: "Observed" }, { ...node, state: "Disabled" }])).toHaveLength(1);
    const home = (verified: boolean) => ({ id: "h", name: "Home", readState: { verified } }) as OperatorHome;
    expect(unverifiedConnections([home(true), home(false)])).toMatchObject([{ kind: "unverifiedConnection", subject: "Home" }]);
  });
});
