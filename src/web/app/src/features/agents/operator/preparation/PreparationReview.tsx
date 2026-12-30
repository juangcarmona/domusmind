import type { PreparationReview as Review } from "./preparationApi";

export function PreparationReview({ review, es }: { review: Review; es: boolean }) {
  return <section aria-label={es ? "Archivos capturados" : "Captured files"}>
    <h2>{es ? "Archivos capturados" : "Captured files"}</h2><p>{es ? "Artefacto" : "Artifact"}: <code>{review.artifactSha256}</code></p>
    {review.changes.map(change => <article key={change.path}>
      <h3>{change.path} · {change.kind}</h3>
      <h4>{es ? "Antes" : "Before"}</h4><pre>{change.before ?? (es ? "No existía" : "Did not exist")}</pre>
      <h4>{es ? "Después" : "After"}</h4><pre>{change.after ?? (es ? "Eliminado" : "Deleted")}</pre>
    </article>)}
    <p>{es ? "Archivos nuevos" : "Untracked files"}: {review.untrackedPaths.join(", ") || "—"}</p>
    <section aria-label={es ? "Prueba observada" : "Witnessed test"}><h2>{es ? "Prueba observada" : "Witnessed test"}</h2>
      <p><code>{review.testCommand ?? "—"}</code> · {review.testOutcome} · {es ? "salida" : "exit"}: {review.testExitCode ?? "—"}</p>
      <p>{review.testStartedAt} — {review.testFinishedAt}</p><p>{review.testOutputSha256}</p>
      <p>{es ? "Una salida correcta no garantiza que el código haya comprobado todas las aserciones." : "A successful exit does not prove that the source exercised every assertion."}</p>
    </section>
    {review.unverifiedEngineClaims && <section aria-label={es ? "Afirmaciones sin verificar" : "Unverified engine claims"}>
      <h2>{es ? "Afirmaciones sin verificar" : "Unverified engine claims"}</h2><pre>{review.unverifiedEngineClaims}</pre>
    </section>}
  </section>;
}
