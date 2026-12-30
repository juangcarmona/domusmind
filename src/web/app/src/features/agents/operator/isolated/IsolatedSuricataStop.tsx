import { useEffect, useRef } from "react";
import { useMutation } from "@tanstack/react-query";
import { isolatedSuricataApi as api } from "./isolatedSuricataApi";
import { isolatedSuricataMessages } from "./isolatedSuricataMessages";

export function IsolatedSuricataStop({ id, requested, language, refresh }: {
  id: string; requested: boolean; language?: string; refresh: () => void;
}) {
  const copy = isolatedSuricataMessages(language);
  const scope = useRef<AbortController | null>(null);
  useEffect(() => { const controller = new AbortController(); scope.current = controller; return () => controller.abort(); }, []);
  const stop = useMutation({ mutationFn: () => api.cancel(id, scope.current?.signal),
    onSuccess: () => { if (scope.current?.signal.aborted === false) refresh(); } });
  return <div>
    {stop.isError && <p role="alert">{copy.stopFailed}</p>}
    {requested || stop.isSuccess ? <p role="status">{copy.stopping}</p>
      : <button type="button" disabled={stop.isPending} onClick={() => stop.mutate()}>{copy.stop}</button>}
  </div>;
}
