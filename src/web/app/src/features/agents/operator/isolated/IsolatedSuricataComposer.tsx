import { useEffect, useRef, useState, type FormEvent } from "react";
import { useMutation } from "@tanstack/react-query";
import { isolatedSuricataApi as api, type NewIsolatedQuestion } from "./isolatedSuricataApi";
import { isolatedSuricataMessages } from "./isolatedSuricataMessages";

export function IsolatedSuricataComposer({ revision, blocked, language, accepted }: {
  revision: string; blocked: boolean; language?: string; accepted: (id: string) => void;
}) {
  const copy = isolatedSuricataMessages(language);
  const [text, setText] = useState("");
  const attempt = useRef<NewIsolatedQuestion | null>(null);
  const scope = useRef<AbortController | null>(null);
  useEffect(() => { const controller = new AbortController(); scope.current = controller; return () => controller.abort(); }, []);
  const send = useMutation({
    mutationFn: (body: NewIsolatedQuestion) => api.send(body, scope.current?.signal),
    onSuccess: result => {
      if (scope.current?.signal.aborted !== false) return;
      attempt.current = null;
      setText("");
      accepted(result.id);
    },
  });
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (blocked || send.isPending || !text.trim()) return;
    attempt.current ??= { text: text.trim(), requestId: crypto.randomUUID(), revision };
    send.mutate(attempt.current);
  }
  return <form className="personal-agent-composer" onSubmit={submit}>
    <label htmlFor="isolated-suricata-question">{copy.question}</label>
    <textarea id="isolated-suricata-question" rows={3} required maxLength={4000} value={text}
      readOnly={send.isPending || send.isError} disabled={blocked} onChange={event => setText(event.target.value)} />
    {send.isError && <p role="alert">{copy.unconfirmed}</p>}
    <button className="c-button" type="submit" disabled={blocked || send.isPending || !text.trim()}>{send.isError ? copy.retry : copy.run}</button>
  </form>;
}
