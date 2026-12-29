#!/usr/bin/env node
// Turns the browser report into a PDaC evidence document, so the Product Explorer can show recorded test results.
//   node tools/product-evidence/evidence.mjs <e2e-report/results.json> <output.json>
// A sidecar cites from a whole file, so a file is one result: it passed only when every journey in it passed.
// Only citations of a Structured Behaviour, or of one scenario by its anchor, become evidence. ProductShape applies a
// citation of a whole requirement to every scenario without an id, and one test would then make all of them look checked.
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const E2E = 'src/web/app/e2e';

export function parseSidecar(text) {
  return text.split(/^\s*- id:/m).slice(1).map((entry) => {
    const field = (name) => new RegExp(`^\\s*${name}:\\s*"?([^\\s"]+)`, 'm').exec(entry)?.[1];
    const anchor = field('anchor');
    return { id: /^\s*"?([A-Z0-9-]+)/.exec(entry)[1], digest: field('digest'), ...(anchor && { anchor }) };
  });
}

export const isSpecific = ({ id, anchor }) => id.startsWith('SB-') || Boolean(anchor);

/** The journeys of one spec file, whose title starts with the name of the file. */
export function outcomeOf(tests) {
  if (tests.some(({ status }) => status === 'failed')) return 'failed';
  return tests.every(({ status }) => status === 'passed') ? 'passed' : 'inconclusive';
}

export function buildEvidence(report, sidecars) {
  const results = [];
  let broad = 0;
  for (const [spec, citations] of [...sidecars].sort(([a], [b]) => a.localeCompare(b))) {
    const tests = report.tests.filter(({ title }) => title.startsWith(`${spec} › `));
    const specific = citations.filter(isSpecific);
    broad += citations.length - specific.length;
    if (tests.length === 0 || specific.length === 0) continue;
    results.push({ 'test-id': `${E2E}/${spec}`, level: 'end-to-end', outcome: outcomeOf(tests), citations: specific });
  }
  return {
    broad,
    document: results.length === 0 ? null : {
      format: 'pdac-verification-evidence/v1alpha1',
      provider: 'domusmind-browser-journeys',
      'run-id': report.metadata.runId,
      revision: report.metadata.commitSha,
      results,
    },
  };
}

function readSidecars(folder) {
  const sidecars = new Map();
  for (const name of readdirSync(folder).filter((file) => file.endsWith('.citations.yml'))) {
    const stem = name.slice(0, -'.citations.yml'.length);
    const spec = [`${stem}.ts`, `${stem}.e2e.ts`].find((file) => file.endsWith('.e2e.ts') && existsSync(join(folder, file)));
    if (!spec) continue;
    const known = sidecars.get(spec) ?? [];
    const added = parseSidecar(readFileSync(join(folder, name), 'utf8'))
      .filter((citation) => !known.some(({ id, anchor }) => id === citation.id && anchor === citation.anchor));
    sidecars.set(spec, [...known, ...added]);
  }
  return sidecars;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [input, output] = process.argv.slice(2);
  const { document, broad } = buildEvidence(JSON.parse(readFileSync(input, 'utf8')), readSidecars(E2E));
  if (document) writeFileSync(output, `${JSON.stringify(document, null, 2)}\n`);
  console.log(`${document?.results.length ?? 0} result(s) written. ${broad} citation(s) of whole rules, use cases or requirements are not evidence for a scenario.`);
}
