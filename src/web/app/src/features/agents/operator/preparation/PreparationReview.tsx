import translationCatalog from "../../../../i18n";
import type { PreparationReview as Review } from "./preparationApi";

export function PreparationReview({ review, es }: { review: Review; es: boolean }) {
  const operatorText = translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common");
  return <section aria-label={operatorText("embedded.operator143")}>
    <h2>{operatorText("embedded.operator144")}</h2><p>{operatorText("embedded.operator145")}: <code>{review.artifactSha256}</code></p>
    {review.changes.map(change => <article key={change.path}>
      <h3>{change.path} · {change.kind}</h3>
      <h4>{operatorText("embedded.operator146")}</h4><pre>{change.before ?? (operatorText("embedded.operator147"))}</pre>
      <h4>{operatorText("embedded.operator148")}</h4><pre>{change.after ?? (operatorText("embedded.operator149"))}</pre>
    </article>)}
    <p>{operatorText("embedded.operator150")}: {review.untrackedPaths.join(", ") || "—"}</p>
    <section aria-label={operatorText("embedded.operator151")}><h2>{operatorText("embedded.operator152")}</h2>
      <p><code>{review.testCommand ?? "—"}</code> · {review.testOutcome} · {operatorText("embedded.operator153")}: {review.testExitCode ?? "—"}</p>
      <p>{review.testStartedAt} — {review.testFinishedAt}</p><p>{review.testOutputSha256}</p>
      <p>{operatorText("embedded.operator154")}</p>
    </section>
    {review.unverifiedEngineClaims && <section aria-label={operatorText("embedded.operator155")}>
      <h2>{operatorText("embedded.operator156")}</h2><pre>{review.unverifiedEngineClaims}</pre>
    </section>}
  </section>;
}
