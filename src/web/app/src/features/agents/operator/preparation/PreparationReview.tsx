import translationCatalog from "../../../../i18n";
import type { PreparationReview as Review } from "./preparationApi";

export function PreparationReview({ review, es }: { review: Review; es: boolean }) {
  return <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator143")}>
    <h2>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator144")}</h2><p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator145")}: <code>{review.artifactSha256}</code></p>
    {review.changes.map(change => <article key={change.path}>
      <h3>{change.path} · {change.kind}</h3>
      <h4>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator146")}</h4><pre>{change.before ?? (translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator147"))}</pre>
      <h4>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator148")}</h4><pre>{change.after ?? (translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator149"))}</pre>
    </article>)}
    <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator150")}: {review.untrackedPaths.join(", ") || "—"}</p>
    <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator151")}><h2>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator152")}</h2>
      <p><code>{review.testCommand ?? "—"}</code> · {review.testOutcome} · {translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator153")}: {review.testExitCode ?? "—"}</p>
      <p>{review.testStartedAt} — {review.testFinishedAt}</p><p>{review.testOutputSha256}</p>
      <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator154")}</p>
    </section>
    {review.unverifiedEngineClaims && <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator155")}>
      <h2>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator156")}</h2><pre>{review.unverifiedEngineClaims}</pre>
    </section>}
  </section>;
}
