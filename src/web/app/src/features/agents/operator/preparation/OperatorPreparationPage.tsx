import translationCatalog from "../../../../i18n";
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
    <header className="chats-header"><Link to="/administration/machines/suricata">Suricata</Link><h2>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator7")}</h2></header>
    <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator8")}</p>
    {failed ? <p role="alert">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator9")}
      <button type="button" onClick={() => { void profile.refetch(); if (id) void turn.refetch(); }}>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator10")}</button></p>
      : profile.isPending || !!id && turn.isPending ? <p role="status">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator11")}</p>
        : profile.data && <section className="chats-conversation" aria-label={translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator12")}>
          <p>{profile.data.nodeName} · {profile.data.repositoryFullName}</p>
          {!profile.data.ready && <p role="status">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator13")}</p>}
          {current && scope && <article className="chats-message">
            <p>{scope.question}</p><p role="status">{current.status}</p>
            {current.executionId && <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator14")}: <code>{current.executionId}</code></p>}
            {current.status === "Unknown" && <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator15")}</p>}
            {!current.processStopped && <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator16")}</p>}
            <h2>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator17")}</h2>
            <p>{scope.repositoryFullName} · #{scope.repositoryId} · <code>{scope.baseRevision}</code></p>
            <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator18")}: <code>{scope.sourceSha256}</code></p>
            <p>{scope.nodeName} · {scope.modelName} · {scope.runtimeSeconds}s · {scope.workspaceBytes} bytes · {scope.workspaceInodes} inodes</p>
            <p>{scope.modelCallsLimit} {translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator19")} · {scope.tokensLimit} tokens · <code>{scope.testCommand}</code></p>
            <ul>{scope.allowedPaths.map(path => <li key={path}><code>{path}</code></li>)}</ul>
            <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator20")}: <time dateTime={current.preview.expiresAt}>{current.preview.expiresAt}</time></p>
            <PreparationActions key={current.preview.id} turn={current} ready={profile.data.ready} es={es} refresh={() => { void turn.refetch(); }} />
            {["AwaitingConfirmation", "Expired"].includes(current.status) && <button type="button" onClick={() => setParams({})}>
              {translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator21")}</button>}
            {current.progress.length > 0 && <details><summary>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator22")}</summary>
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
