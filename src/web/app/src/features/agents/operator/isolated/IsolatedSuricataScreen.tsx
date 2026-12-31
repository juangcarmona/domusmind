import { useQuery } from "@tanstack/react-query";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { executionPending, isolatedSuricataApi as api } from "./isolatedSuricataApi";
import { isolatedSuricataMessages } from "./isolatedSuricataMessages";
import { IsolatedSuricataEvidence } from "./IsolatedSuricataEvidence";
import { IsolatedSuricataComposer } from "./IsolatedSuricataComposer";
import { IsolatedSuricataStop } from "./IsolatedSuricataStop";

export function IsolatedSuricataScreen({ owner }: { owner: string }) {
  const { i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const copy = isolatedSuricataMessages(language);
  const [params, setParams] = useSearchParams();
  const id = params.get("request");
  const profile = useQuery({ queryKey: ["isolated-suricata", owner, "profile"], queryFn: ({ signal }) => api.profile(signal), refetchInterval: 5000 });
  const turn = useQuery({ queryKey: ["isolated-suricata", owner, profile.data?.revision, profile.data?.nodeId, id],
    enabled: !!id && profile.isSuccess, queryFn: ({ signal }) => api.read(id!, signal),
    refetchInterval: query => executionPending(query.state.data) || !query.state.data ? 1000 : false });
  const failed = profile.isError || !!id && turn.isError;
  const current = turn.data;
  const execution = current?.execution;
  const pending = executionPending(current);
  return <div className="chats-page personal-agent-chat isolated-suricata">
    <header className="chats-header"><Link to="/administration/machines/suricata">{copy.readOnly}</Link><h2>{copy.title}</h2></header>
    <p>{copy.scope}</p>
    {failed ? <p role="alert">{copy.unavailable} <button type="button" onClick={() => {
      void profile.refetch(); if (id) void turn.refetch();
    }}>{copy.reload}</button></p>
      : profile.isPending || !!id && turn.isPending ? <p role="status">{copy.loading}</p>
        : profile.data && <section className="chats-conversation" aria-label={copy.title}>
          <p>{copy.node}: <strong>{profile.data.nodeName}</strong>{execution && <> · OpenCode {execution.engineVersion}</>}</p>
          {current && <article className="chats-message"><p>{current.question}</p><p role="status">{copy.status(current.status)}</p>
            {current.status === "Unknown" && <p>{copy.unknown}</p>}
            {execution?.processStopped === false && current.status === "Unknown" && <p>{copy.unconfirmedStop}</p>}
            {execution?.processStopped && <p>{copy.stopped}</p>}
            {pending && <IsolatedSuricataStop key={current.id} id={current.id} requested={execution?.stopRequested ?? false}
              language={language} refresh={() => { void turn.refetch(); }} />}
            {execution && <IsolatedSuricataEvidence execution={execution} published={current.status === "completed"} language={language} />}
          </article>}
          <IsolatedSuricataComposer key={`${profile.data.nodeId}:${profile.data.revision}`} revision={profile.data.revision} blocked={pending} language={language}
            accepted={accepted => setParams({ request: accepted })} />
        </section>}
  </div>;
}
