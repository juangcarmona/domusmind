import type { IsolatedExecution } from "./isolatedSuricataApi";
import { isolatedSuricataMessages } from "./isolatedSuricataMessages";

type Reading = { requestId: string; source: string; observedAt: string; values: Record<string, string> };
function originalReadings(json?: string | null): Reading[] {
  if (!json || json.length > 32768) return [];
  try {
    const readings: unknown = JSON.parse(json);
    if (!Array.isArray(readings) || readings.length !== 3) return [];
    return readings.filter((value): value is Reading => value && typeof value.requestId === "string" && typeof value.source === "string"
      && typeof value.observedAt === "string" && value.values && typeof value.values === "object"
      && Object.keys(value.values).length <= 3 && Object.values(value.values).every(item => typeof item === "string"));
  } catch { return []; }
}

export function IsolatedSuricataEvidence({ execution, published, language }: { execution: IsolatedExecution; published: boolean; language?: string }) {
  const copy = isolatedSuricataMessages(language);
  const readings = originalReadings(execution.evidenceJson);
  return <div className="isolated-suricata-evidence">
    {execution.progress.length > 0 && <section aria-label={copy.progress}><h2>{copy.progress}</h2><ol>
      {execution.progress.map(event => <li key={event.sequence}>{copy.status(event.state)} · <time dateTime={event.observedAt}>{event.observedAt}</time></li>)}
    </ol></section>}
    {readings.length > 0 && <section aria-label={copy.facts}><h2>{copy.facts}</h2>
      {readings.map(reading => <article key={reading.requestId}><p><strong>{reading.source}</strong><br />
        <time dateTime={reading.observedAt}>{reading.observedAt}</time></p><dl>
        {Object.entries(reading.values).map(([name, value]) => <div key={name}><dt>{name}</dt><dd>{value}</dd></div>)}
      </dl></article>)}
    </section>}
    {published && execution.state === "Succeeded" && execution.processStopped && execution.interpretation
      && <section aria-label={copy.interpretation}><h2>{copy.interpretation}</h2><p className="isolated-suricata-answer">{execution.interpretation}</p></section>}
  </div>;
}
