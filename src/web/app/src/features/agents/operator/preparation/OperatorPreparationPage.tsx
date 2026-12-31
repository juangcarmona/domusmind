import { useEffect, useState } from "react";
import { QueryClient, QueryClientProvider, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../../../auth/AuthProvider";
import { preparationApi as api, preparationPending } from "./preparationApi";
import { PreparationComposer } from "./PreparationComposer";
import { PreparationActions } from "./PreparationActions";
import { PreparationReview } from "./PreparationReview";
import { ApplicationPanel } from "../application/ApplicationPanel";
import "../../../chats/pages/chats.css";
import "../../personal/personalAgentChat.css";
import "./preparation.css";

export function OperatorPreparationPage() {
  const { user } = useAuth();
  return user ? <PrivatePreparation key={user.userId} owner={user.userId} /> : null;
}
function PrivatePreparation({ owner }: { owner: string }) {
  const [client] = useState(() => new QueryClient({ defaultOptions: {
    queries: { retry: false, gcTime: 0, staleTime: 0, refetchOnWindowFocus: true }, mutations: { retry: false, gcTime: 0 },
  } }));
  useEffect(() => () => { void client.cancelQueries(); client.clear(); }, [client]);
  return <QueryClientProvider client={client}><PreparationScreen owner={owner} /></QueryClientProvider>;
}
function PreparationScreen({ owner }: { owner: string }) {
  const client = useQueryClient();
  const { i18n } = useTranslation();
  const es = i18n.resolvedLanguage?.startsWith("es") ?? false;
  const [params, setParams] = useSearchParams();
  const id = params.get("request");
  const profile = useQuery({ queryKey: ["repository-preparation", owner, "profile"], queryFn: ({ signal }) => api.profile(signal), refetchInterval: 5000 });
  const turn = useQuery({ queryKey: ["repository-preparation", owner, profile.data?.revision, profile.data?.nodeId, id], enabled: !!id && profile.isSuccess,
    queryFn: ({ signal }) => api.read(id!, signal), refetchInterval: query => !query.state.data || preparationPending(query.state.data) || query.state.data.status === "AwaitingConfirmation" ? 1000 : false });
  const failed = profile.isError || !!id && turn.isError;
  useEffect(() => {
    if (profile.isError) {
      void client.cancelQueries({ predicate: query => query.queryKey[0] === "repository-preparation" && query.queryKey[2] !== "profile" });
      client.removeQueries({ predicate: query => query.queryKey[0] === "repository-preparation" && query.queryKey[2] !== "profile" });
    }
  }, [client, profile.isError]);
  const current = turn.data;
  const scope = current?.preview.scope;
  return <div className="chats-page personal-agent-chat repository-preparation">
    <header className="chats-header"><Link to="/administration/machines/suricata">Suricata</Link><h2>{es ? "Suricata · preparar cambios" : "Suricata · prepare changes"}</h2></header>
    <p>{es ? "Prepara una copia desechable del código inscrito. Revisa los archivos y las pruebas antes de cualquier aplicación posterior." : "Prepare a disposable copy of enrolled source. Review files and tests before any later application."}</p>
    {failed ? <p role="alert">{es ? "Los datos privados están ocultos. Recarga para comprobar el acceso." : "Private data is hidden. Reload to check access."}
      <button type="button" onClick={() => { void profile.refetch(); if (id) void turn.refetch(); }}>{es ? "Recargar" : "Reload"}</button></p>
      : profile.isPending || !!id && turn.isPending ? <p role="status">{es ? "Cargando…" : "Loading…"}</p>
        : profile.data && <section className="chats-conversation" aria-label={es ? "Preparación" : "Preparation"}>
          <p>{profile.data.nodeName} · {profile.data.repositoryFullName}</p>
          {!profile.data.ready && <p role="status">{es ? "El nodo no está disponible para nuevas preparaciones." : "The node is unavailable for new preparations."}</p>}
          {current && scope && <article className="chats-message">
            <p>{scope.question}</p><p role="status">{current.status}</p>
            {current.executionId && <p>{es ? "Ejecución" : "Execution"}: <code>{current.executionId}</code></p>}
            {current.status === "Unknown" && <p>{es ? "El resultado es incierto. No se volverá a ejecutar automáticamente." : "The result is uncertain. It will not run again automatically."}</p>}
            {!current.processStopped && <p>{es ? "La parada del proceso aún no está confirmada." : "Process termination is not confirmed yet."}</p>}
            <h2>{es ? "Alcance de esta preparación" : "Scope of this preparation"}</h2>
            <p>{scope.repositoryFullName} · #{scope.repositoryId} · <code>{scope.baseRevision}</code></p>
            <p>{es ? "Fuente" : "Source"}: <code>{scope.sourceSha256}</code></p>
            <p>{scope.nodeName} · {scope.modelName} · {scope.runtimeSeconds}s · {scope.workspaceBytes} bytes · {scope.workspaceInodes} inodes</p>
            <p>{scope.modelCallsLimit} {es ? "llamadas" : "calls"} · {scope.tokensLimit} tokens · <code>{scope.testCommand}</code></p>
            <ul>{scope.allowedPaths.map(path => <li key={path}><code>{path}</code></li>)}</ul>
            <p>{es ? "Confirmación válida hasta" : "Confirmation valid until"}: <time dateTime={current.preview.expiresAt}>{current.preview.expiresAt}</time></p>
            <PreparationActions key={current.preview.id} turn={current} ready={profile.data.ready} es={es} refresh={() => { void turn.refetch(); }} />
            {["AwaitingConfirmation", "Expired"].includes(current.status) && <button type="button" onClick={() => setParams({})}>
              {es ? "Descartar vista previa" : "Discard preview"}</button>}
            {current.progress.length > 0 && <details><summary>{es ? "Progreso observado" : "Observed progress"}</summary>
              <ol>{current.progress.map(event => <li key={event.sequence}>{event.state} · <time dateTime={event.observedAt}>{event.observedAt}</time></li>)}</ol>
            </details>}
            {current.review && <PreparationReview review={current.review} es={es} />}
            {current.review && <ApplicationPanel key={current.preview.id} preparation={current} owner={owner} es={es} />}
          </article>}
          <PreparationComposer key={`${profile.data.nodeId}:${profile.data.revision}`} revision={profile.data.revision}
            blocked={!profile.data.ready || preparationPending(current) || current?.status === "AwaitingConfirmation"} es={es}
            accepted={accepted => setParams({ request: accepted })} />
        </section>}
  </div>;
}
