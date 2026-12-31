import translationCatalog from "../../../../i18n";
import type { ApplicationTurn } from "./applicationApi";

export function ApplicationResult({ turn, es }: { turn: ApplicationTurn; es: boolean }) {
  const { scope } = turn.preview;
  return <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator123")}>
    <h2>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator124")}</h2><p role="status">{turn.status}</p>
    <p>{scope.targetLabel} · {scope.nodeName}</p>
    <p>{scope.repositoryFullName} · #{scope.repositoryId} · <code>{scope.baseRevision}</code></p>
    <p><code>{scope.sourcePath}</code> · {scope.maximumFileBytes} bytes · {scope.runtimeSeconds}s</p>
    <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator125")}: <code>{scope.artifactSha256}</code></p>
    <h3>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator126")}</h3><pre>{scope.before}</pre><p><code>{scope.beforeSha256}</code></p>
    <h3>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator127")}</h3><pre>{scope.after}</pre><p><code>{scope.afterSha256}</code></p>
    {!turn.preview.confirmed && <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator128")}: <time dateTime={turn.preview.expiresAt}>{turn.preview.expiresAt}</time></p>}
    {turn.status === "Unknown" && <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator129")}</p>}
    {!turn.processStopped && <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator130")}</p>}
    {turn.observation && <section aria-label={translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator131")}>
      <h3>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator132")}</h3>
      <p>{turn.observation.outcome} · <time dateTime={turn.observation.observedAt}>{turn.observation.observedAt}</time></p>
      <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator133")}: <code>{turn.observation.observedSha256 ?? "—"}</code></p>
      <p>{translationCatalog.getFixedT(es ? "es" : translationCatalog.language, "common")("embedded.operator134")}: <code>{turn.observation.observedBaseRevision ?? "—"}</code></p>
    </section>}
  </section>;
}
