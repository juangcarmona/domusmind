import translationCatalog from "../../../../i18n";
import { useEffect, useRef } from "react";
import { useMutation } from "@tanstack/react-query";
import { preparationApi as api, preparationPending, type PreparationTurn } from "./preparationApi";

export function PreparationActions({ turn, ready, es, refresh }: { turn: PreparationTurn; ready: boolean; es: boolean; refresh: () => void }) {
  const scope = useRef<AbortController | null>(null);
  useEffect(() => { const controller = new AbortController(); scope.current = controller; return () => controller.abort(); }, []);
  const confirm = useMutation({ mutationFn: () => api.confirm(turn.preview, scope.current?.signal),
    onSuccess: () => { if (scope.current?.signal.aborted === false) refresh(); } });
  const cancel = useMutation({ mutationFn: () => api.cancel(turn.preview.id, scope.current?.signal),
    onSuccess: () => { if (scope.current?.signal.aborted === false) refresh(); } });
  return <div>
    {(confirm.isError || cancel.isError) && <p role="alert">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator135")}</p>}
    {turn.status === "AwaitingConfirmation" && <button type="button" className="c-button" disabled={!ready || confirm.isPending}
      onClick={() => confirm.mutate()}>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator136")}</button>}
    {preparationPending(turn) && (cancel.isSuccess || turn.status === "Stopping"
      ? <p role="status">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator137")}</p>
      : <button type="button" disabled={cancel.isPending} onClick={() => cancel.mutate()}>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator138")}</button>)}
  </div>;
}
