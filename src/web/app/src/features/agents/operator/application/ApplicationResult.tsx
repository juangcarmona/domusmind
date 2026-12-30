import type { ApplicationTurn } from "./applicationApi";

export function ApplicationResult({ turn, es }: { turn: ApplicationTurn; es: boolean }) {
  const { scope } = turn.preview;
  return <section aria-label={es ? "Sustitución del archivo" : "File replacement"}>
    <h2>{es ? "Sustitución del archivo" : "File replacement"}</h2><p role="status">{turn.status}</p>
    <p>{scope.targetLabel} · {scope.nodeName}</p>
    <p>{scope.repositoryFullName} · #{scope.repositoryId} · <code>{scope.baseRevision}</code></p>
    <p><code>{scope.sourcePath}</code> · {scope.maximumFileBytes} bytes · {scope.runtimeSeconds}s</p>
    <p>{es ? "Artefacto revisado" : "Reviewed artifact"}: <code>{scope.artifactSha256}</code></p>
    <h3>{es ? "Antes" : "Before"}</h3><pre>{scope.before}</pre><p><code>{scope.beforeSha256}</code></p>
    <h3>{es ? "Después" : "After"}</h3><pre>{scope.after}</pre><p><code>{scope.afterSha256}</code></p>
    {!turn.preview.confirmed && <p>{es ? "Confirmación válida hasta" : "Confirmation valid until"}: <time dateTime={turn.preview.expiresAt}>{turn.preview.expiresAt}</time></p>}
    {turn.status === "Unknown" && <p>{es ? "El resultado es incierto. No se repetirá la escritura. Un administrador debe revisar el destino antes de autorizar otra aplicación." : "The result is uncertain. The write will not repeat. An administrator must review the target before authorizing another application."}</p>}
    {!turn.processStopped && <p>{es ? "La finalización de la operación aún no está confirmada." : "Operation completion is not confirmed yet."}</p>}
    {turn.observation && <section aria-label={es ? "Resultado observado" : "Observed result"}>
      <h3>{es ? "Resultado observado" : "Observed result"}</h3>
      <p>{turn.observation.outcome} · <time dateTime={turn.observation.observedAt}>{turn.observation.observedAt}</time></p>
      <p>{es ? "Archivo observado" : "Observed file"}: <code>{turn.observation.observedSha256 ?? "—"}</code></p>
      <p>{es ? "Revisión observada" : "Observed revision"}: <code>{turn.observation.observedBaseRevision ?? "—"}</code></p>
    </section>}
  </section>;
}
