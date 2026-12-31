import translationCatalog from "../../../../i18n";
import { useEffect, useRef } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useSearchParams } from "react-router-dom";
import type { PreparationTurn } from "../preparation/preparationApi";
import { applicationApi as api, applicationPending, type NewApplication } from "./applicationApi";
import { ApplicationResult } from "./ApplicationResult";

export function ApplicationPanel({ preparation, owner, es }: { preparation: PreparationTurn; owner: string; es: boolean }) {
  const client = useQueryClient();
  const [params, setParams] = useSearchParams();
  const id = params.get("application");
  const profile = useQuery({ queryKey: ["repository-application", owner, "profile"], queryFn: ({ signal }) => api.profile(signal), refetchInterval: 5000 });
  const key = ["repository-application", owner, profile.data?.revision, profile.data?.nodeId, id];
  const turn = useQuery({ queryKey: key, enabled: !!id && profile.isSuccess, queryFn: ({ signal }) => api.read(id!, signal),
    refetchInterval: query => !query.state.data || applicationPending(query.state.data) || query.state.data.status === "AwaitingConfirmation" ? 1000 : false });
  const controller = useRef<AbortController | null>(null);
  const attempt = useRef<NewApplication | null>(null);
  useEffect(() => { const scope = new AbortController(); controller.current = scope; return () => scope.abort(); }, []);
  useEffect(() => {
    if (profile.isError) {
      void client.cancelQueries({ predicate: query => query.queryKey[0] === "repository-application" && query.queryKey[2] !== "profile" });
      client.removeQueries({ predicate: query => query.queryKey[0] === "repository-application" && query.queryKey[2] !== "profile" });
    }
  }, [client, profile.isError]);
  const propose = useMutation({ mutationFn: (body: NewApplication) => api.propose(body, controller.current?.signal), onSuccess: preview => {
    if (controller.current?.signal.aborted !== false) return;
    const next = new URLSearchParams(params); next.set("application", preview.id); setParams(next);
  } });
  const confirm = useMutation({ mutationFn: () => api.confirm(turn.data!.preview, controller.current?.signal), onSuccess: () => { void turn.refetch(); } });
  const cancel = useMutation({ mutationFn: () => api.cancel(id!, controller.current?.signal), onSuccess: () => { void turn.refetch(); } });
  const review = preparation.review;
  const eligible = preparation.status === "Succeeded" && preparation.processStopped && review?.changes.length === 1
    && review.changes[0].kind === "modified" && review.changes[0].before !== null && review.changes[0].after !== null
    && review.untrackedPaths.length === 0 && review.testOutcome === "exited" && review.testExitCode === 0;
  if (profile.isPending) return null;
  if (profile.isError) return id ? <p role="alert">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator112")}</p> : null;
  if (turn.isError || turn.data && turn.data.preview.scope.preparationId !== preparation.preview.id)
    return <p role="alert">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator113")}</p>;
  if (id && turn.isPending) return <p role="status">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator114")}</p>;
  const current = turn.data;
  return <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator115")}>
    {!id && eligible && <button type="button" disabled={!profile.data?.ready || propose.isPending} onClick={() => {
      if (!profile.data?.ready || !review) return;
      attempt.current ??= { requestId: crypto.randomUUID(), preparationId: preparation.preview.id, revision: profile.data.revision, artifactSha256: review.artifactSha256 };
      propose.mutate(attempt.current);
    }}>{propose.isError ? translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator116") : translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator117")}</button>}
    {(propose.isError || confirm.isError || cancel.isError) && <p role="alert">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator118")}</p>}
    {current && <>
      <ApplicationResult turn={current} es={es} />
      {current.status === "AwaitingConfirmation" && <button type="button" className="c-button" disabled={!profile.data?.ready || confirm.isPending}
        onClick={() => confirm.mutate()}>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator119")}</button>}
      {applicationPending(current) && (cancel.isSuccess || current.status === "Stopping"
        ? <p role="status">{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator120")}</p>
        : <button type="button" disabled={cancel.isPending} onClick={() => cancel.mutate()}>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator121")}</button>)}
      {["AwaitingConfirmation", "Expired"].includes(current.status) && <button type="button" onClick={() => {
        const next = new URLSearchParams(params); next.delete("application"); setParams(next); attempt.current = null;
      }}>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator122")}</button>}
    </>}
  </section>;
}
