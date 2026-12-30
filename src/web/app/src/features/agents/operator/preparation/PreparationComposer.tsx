import { useEffect, useRef, useState, type FormEvent } from "react";
import { useMutation } from "@tanstack/react-query";
import { preparationApi as api, type NewPreparation } from "./preparationApi";

export function PreparationComposer({ revision, blocked, es, accepted }: { revision: string; blocked: boolean; es: boolean; accepted: (id: string) => void }) {
  const [text, setText] = useState("");
  const attempt = useRef<NewPreparation | null>(null);
  const scope = useRef<AbortController | null>(null);
  useEffect(() => { const controller = new AbortController(); scope.current = controller; return () => controller.abort(); }, []);
  const propose = useMutation({ mutationFn: (body: NewPreparation) => api.propose(body, scope.current?.signal), onSuccess: preview => {
    if (scope.current?.signal.aborted !== false) return;
    attempt.current = null; setText(""); accepted(preview.id);
  } });
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (blocked || propose.isPending || !text.trim()) return;
    attempt.current ??= { requestId: crypto.randomUUID(), revision, text: text.trim() };
    propose.mutate(attempt.current);
  }
  return <form className="personal-agent-composer" onSubmit={submit}>
    <label htmlFor="preparation-question">{es ? "Cambio que quieres preparar" : "Change to prepare"}</label>
    <textarea id="preparation-question" required maxLength={4000} rows={3} value={text} disabled={blocked}
      readOnly={propose.isPending || propose.isError} onChange={event => setText(event.target.value)} />
    {propose.isError && <p role="alert">{es ? "No se confirmó la propuesta. Recupera la misma petición." : "Proposal unconfirmed. Recover the same request."}</p>}
    <button className="c-button" type="submit" disabled={blocked || propose.isPending || !text.trim()}>
      {propose.isError ? es ? "Recuperar petición" : "Recover request" : es ? "Ver alcance" : "Preview scope"}</button>
  </form>;
}
