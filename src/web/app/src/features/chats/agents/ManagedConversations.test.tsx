import { renderToStaticMarkup } from "react-dom/server";
import { expect, it, vi } from "vitest";
import { ManagedConversations } from "./ManagedConversations";
import { ChatTurn } from "./ChatTurn";
import type { ConversationTurn } from "./agentConversationsApi";

const turn: ConversationTurn = {
  text: "Rehearsal at 20:00", createdAt: "2030-05-04T10:00:00Z",
  request: {
    id: "turn", status: "completed", agent: "owl", contributions: [], documentsConsulted: false,
    outcomeCode: null, answeredBy: null, answer: "Rehearsal",
    plan: { status: "confirm", canConfirm: true, date: "2030-05-04", name: null, notifyGroup: false, groupUnavailable: false },
  },
};

vi.mock("react-i18next", () => ({ useTranslation: () => ({ t: (key: string) => key }) }));
vi.mock("./ConversationHistory", () => ({ ConversationHistory: () => null }));
vi.mock("./useAgentConversation", () => ({ useAgentConversation: () => ({ current: { turns: [turn] } }) }));
vi.mock("react", async importOriginal => {
  const react = await importOriginal<typeof import("react")>();
  return { ...react, useState: (initial: unknown) => react.useState(initial === "" ? "child" : initial) };
});

it("shows a child's offer to a manager without decision buttons", () => {
  const html = renderToStaticMarkup(<ManagedConversations children={[{ memberId: "child", name: "Vera" }]} />);
  expect(html).toContain("Rehearsal");
  expect(html).not.toContain("<button");
});

it("lets the requester decline the offer", () => {
  const html = renderToStaticMarkup(<ChatTurn turn={turn} />);
  expect(html).toContain("plan.accept");
  expect(html).toContain("plan.cancel");
});
