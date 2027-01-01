import { useEffect, useState } from "react";
import { agentConversationsApi, type AgentConversation, type ConversationTurn } from "./agentConversationsApi";
import { agentRequestsApi, isPending } from "./agentRequestsApi";

export function useAgentConversation(id?: string, childId?: string) {
  const [snapshot, setSnapshot] = useState<AgentConversation>();
  const [failedId, setFailedId] = useState<string>();
  const [loadAttempt, setLoadAttempt] = useState(0);
  const [pollAttempt, setPollAttempt] = useState(0);
  const [connectionLost, setConnectionLost] = useState(false);
  const [responseRevision, setResponseRevision] = useState(0);
  const [olderState, setOlderState] = useState<{ id: string; status: "loading" | "failed" }>();
  const current = snapshot?.id === id ? snapshot : undefined;
  const liveId = !childId ? current?.turns.filter(turn => isPending(turn.request.status)).at(-1)?.request.id : undefined;

  useEffect(() => {
    if (!id) return;
    const controller = new AbortController();
    void agentConversationsApi.get(id, controller.signal, 0, childId).then(result => {
      if (!controller.signal.aborted) {
        setSnapshot(result);
        setFailedId(undefined);
      }
    }).catch(() => { if (!controller.signal.aborted) setFailedId(id); });
    return () => controller.abort();
  }, [id, childId, loadAttempt]);

  useEffect(() => {
    if (!id || !liveId) return;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;
    async function read(conversationId: string, requestId: string) {
      try {
        const response = await agentRequestsApi.get(requestId, controller.signal);
        if (controller.signal.aborted) return;
        setSnapshot(old => old?.id === conversationId
          ? { ...old, turns: old.turns.map(turn => {
            if (turn.request.id === requestId) return { ...turn, request: response };
            if (turn.request.id !== response.plan?.replacesPendingPlan || !turn.request.plan?.canConfirm) return turn;
            const plan = { ...turn.request.plan, canConfirm: false, status: "cancelled" };
            return { ...turn, request: { ...turn.request, plan } };
          }) }
          : old);
        setConnectionLost(false);
        if (isPending(response.status)) timer = setTimeout(() => { void read(conversationId, requestId); }, 1500);
        else setResponseRevision(value => value + 1);
      } catch {
        if (!controller.signal.aborted) setConnectionLost(true);
      }
    }
    void read(id, liveId);
    return () => { controller.abort(); clearTimeout(timer); };
  }, [id, liveId, pollAttempt]);

  function append(conversationId: string, turn: ConversationTurn) {
    setSnapshot(old => old?.id === conversationId
      ? { ...old, turns: [...old.turns.filter(item => item.request.id !== turn.request.id), turn] }
      : { id: conversationId, turns: [turn], hasOlder: false });
    setConnectionLost(false);
    setFailedId(undefined);
  }

  async function loadOlder() {
    if (!current?.hasOlder || olderState?.id === current.id && olderState.status === "loading") return;
    const conversationId = current.id;
    setOlderState({ id: conversationId, status: "loading" });
    try {
      const earlier = await agentConversationsApi.get(conversationId, undefined, current.turns.length, childId);
      setSnapshot(old => {
        if (old?.id !== conversationId) return old;
        const known = new Set(old.turns.map(turn => turn.request.id));
        return { ...old, hasOlder: earlier.hasOlder, turns: [...earlier.turns.filter(turn => !known.has(turn.request.id)), ...old.turns] };
      });
      setOlderState(old => old?.id === conversationId ? undefined : old);
    } catch {
      setOlderState(old => old?.id === conversationId ? { id: conversationId, status: "failed" } : old);
    }
  }

  return {
    current, liveId, responseRevision, append, loadOlder,
    olderStatus: olderState?.id === id ? olderState?.status : undefined,
    loading: !!id && !current && failedId !== id,
    loadFailed: !!id && failedId === id,
    connectionLost: !!liveId && connectionLost,
    retryLoad: () => { setFailedId(undefined); setLoadAttempt(value => value + 1); },
    retryStatus: () => { setConnectionLost(false); setPollAttempt(value => value + 1); },
  };
}
