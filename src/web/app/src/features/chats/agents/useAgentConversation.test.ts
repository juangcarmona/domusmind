import { expect, it, vi } from "vitest";
import { useAgentConversation } from "./useAgentConversation";
import type { AgentConversation } from "./agentConversationsApi";

const pending = { id: "original", status: "completed", plan: { canConfirm: true, status: "confirm" } };
const correction = { id: "correction", status: "claimed" };
const snapshot = {
  id: "thread", hasOlder: false, turns: [{ request: pending }, { request: correction }],
} as unknown as AgentConversation;
const update = vi.fn();
vi.mock("react", () => ({
  useState: (initial: unknown) => initial === undefined && !update.mock.calls.length ? [snapshot, update] : [initial, vi.fn()],
  useEffect: (run: () => void) => run(),
}));
vi.mock("./agentConversationsApi", () => ({ agentConversationsApi: { get: () => new Promise(() => {}) } }));
vi.mock("./agentRequestsApi", () => ({
  isPending: (status: string) => status === "claimed",
  agentRequestsApi: { get: async () => ({
    ...correction, status: "completed", plan: { canConfirm: true, status: "confirm", replacesPendingPlan: pending.id },
  }) },
}));

it("closes the replaced offer as soon as the correction arrives", async () => {
  useAgentConversation("thread");
  await vi.waitFor(() => expect(update).toHaveBeenCalled());
  const current = update.mock.calls[0][0](snapshot) as AgentConversation;
  expect(current.turns.map(turn => turn.request.plan?.canConfirm)).toEqual([false, true]);
});
