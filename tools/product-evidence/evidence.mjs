#!/usr/bin/env node
// Turns test runs into what the Product Explorer and the pull request comment read.
//   evidence.mjs <output-folder> [--browser <e2e-report/results.json>] [--backend <folder with .trx files>]
// It writes evidence-browser.json and evidence-backend.json, two PDaC evidence documents, and tests-browser.json and
// tests-backend.json with the outcome of every test file that cites something.
// A sidecar cites from a whole file, so a file is one result: it passed only when every test in it passed.
// Only citations of a Structured Behaviour, or of one scenario by its anchor, become evidence. ProductShape applies a
// citation of a whole requirement to every scenario without an id, and one test would then make all of them look checked.
import { existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const BROWSER = 'src/web/app/e2e';
const BACKEND = 'tests/backend';
const LEVELS = { 'DomusMind.Domain.Tests': 'domain', 'DomusMind.Application.Tests': 'component' };

/** A Behaviours folder holds tests that use only the API of the composed application, on PostgreSQL. */
export const levelOf = (file) => file.includes('/Behaviours/') ? 'end-to-end' : LEVELS[file.split('/')[2]] ?? 'integration';

export function parseSidecar(text) {
  return text.split(/^\s*- id:/m).slice(1).map((entry) => {
    const field = (name) => new RegExp(`^\\s*${name}:\\s*"?([^\\s"]+)`, 'm').exec(entry)?.[1];
    const anchor = field('anchor');
    return { id: /^\s*"?([A-Z0-9-]+)/.exec(entry)[1], digest: field('digest'), ...(anchor && { anchor }) };
  });
}

export const isSpecific = ({ id, anchor }) => id.startsWith('SB-') || Boolean(anchor);

export function outcomeOf(tests) {
  if (tests.some(({ status }) => status === 'failed')) return 'failed';
  return tests.every(({ status }) => status === 'passed') ? 'passed' : 'inconclusive';
}

/** One row for each test file that cites something and ran: [{ file, level, outcome, tests, citations }]. */
export function citedTests(files, testsOf) {
  return [...files].sort((a, b) => a.file.localeCompare(b.file)).flatMap(({ file, level, citations, ...rest }) => {
    const tests = testsOf({ file, ...rest });
    return tests.length === 0 ? [] : [{ file, level, outcome: outcomeOf(tests), tests: tests.length, citations }];
  });
}

export function evidenceDocument(rows, { provider, runId, revision }) {
  const results = rows.map((row) => ({ ...row, citations: row.citations.filter(isSpecific) })).filter(({ citations }) => citations.length > 0)
    .map(({ file, level, outcome, citations }) => ({ 'test-id': file, level, outcome, citations }));
  return results.length === 0 ? null : { format: 'pdac-verification-evidence/v1alpha1', provider, 'run-id': runId, revision, results };
}

const attribute = (tag, name) => new RegExp(`\\s${name}="([^"]*)"`).exec(tag)?.[1];

/** The tests of a .trx file: [{ class, method, status }]. A theory gives one entry for each case. */
export function parseTrx(text) {
  const methods = new Map([...text.matchAll(/<UnitTest\s[^>]*?>[\s\S]*?<\/UnitTest>/g)].map(([test]) => {
    const method = /<TestMethod\s[^>]*>/.exec(test)[0];
    return [attribute(test, 'id'), { class: attribute(method, 'className'), method: attribute(method, 'name').split('(')[0] }];
  }));
  return [...text.matchAll(/<UnitTestResult\s[^>]*>/g)].map(([result]) => ({
    ...methods.get(attribute(result, 'testId')),
    status: { Passed: 'passed', Failed: 'failed' }[attribute(result, 'outcome')] ?? 'inconclusive',
  }));
}

/** The classes and the methods that a C# file declares. A partial class spreads its methods over several files. */
export function declaredTests(source) {
  const namespace = /^\s*namespace\s+([\w.]+)/m.exec(source)?.[1];
  return {
    classes: new Set([...source.matchAll(/\bclass\s+(\w+)/g)].map(([, name]) => `${namespace}.${name}`)),
    methods: new Set([...source.matchAll(/\bpublic\s+(?:async\s+)?(?:Task|ValueTask|void)\s+(\w+)\s*\(/g)].map(([, name]) => name)),
  };
}

/** Test files with a sidecar. Two sidecars of one file are read as one. */
function sidecarsIn(folder, candidates, describe) {
  const files = new Map();
  for (const name of readdirSync(folder, { recursive: true }).filter((file) => file.endsWith('.citations.yml'))) {
    const stem = join(folder, name).slice(0, -'.citations.yml'.length);
    const file = candidates(stem).find((path) => existsSync(path));
    if (!file) continue;
    const known = files.get(file)?.citations ?? [];
    const added = parseSidecar(readFileSync(join(folder, name), 'utf8'))
      .filter((citation) => !known.some(({ id, anchor }) => id === citation.id && anchor === citation.anchor));
    files.set(file, { file, ...describe(file), citations: [...known, ...added] });
  }
  return files.values();
}

function browserRows(report) {
  const files = sidecarsIn(BROWSER, (stem) => [`${stem}.ts`, `${stem}.e2e.ts`].filter((file) => file.endsWith('.e2e.ts')), () => ({ level: 'end-to-end' }));
  return citedTests(files, ({ file }) => report.tests.filter(({ title }) => title.startsWith(`${file.split('/').at(-1)} › `)));
}

function backendRows(folder) {
  const trx = readdirSync(folder, { recursive: true }).filter((name) => name.endsWith('.trx'));
  const results = trx.flatMap((name) => parseTrx(readFileSync(join(folder, name), 'utf8')));
  const files = sidecarsIn(BACKEND, (stem) => [`${stem}.cs`, stem].filter((file) => file.endsWith('.cs')),
    (file) => ({ level: levelOf(file) }));
  return citedTests(files, ({ file }) => {
    const { classes, methods } = declaredTests(readFileSync(file, 'utf8'));
    return results.filter((result) => classes.has(result.class) && methods.has(result.method));
  });
}

function write(folder, source, rows, run) {
  const document = evidenceDocument(rows, { provider: `domusmind-${source}-tests`, ...run });
  writeFileSync(join(folder, `tests-${source}.json`), `${JSON.stringify({ ...run, tests: rows }, null, 2)}\n`);
  if (document) writeFileSync(join(folder, `evidence-${source}.json`), `${JSON.stringify(document, null, 2)}\n`);
  console.log(`${source}: ${rows.length} test file(s) that cite something ran, ${document?.results.length ?? 0} of them give evidence for a scenario.`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [output, ...options] = process.argv.slice(2);
  const option = (name) => options.includes(name) ? options[options.indexOf(name) + 1] : undefined;
  mkdirSync(output, { recursive: true });
  if (option('--browser')) {
    const report = JSON.parse(readFileSync(option('--browser'), 'utf8'));
    write(output, 'browser', browserRows(report), { runId: report.metadata.runId, revision: report.metadata.commitSha });
  }
  if (option('--backend')) {
    const run = JSON.parse(readFileSync(join(option('--backend'), 'run.json'), 'utf8'));
    write(output, 'backend', backendRows(option('--backend')), run);
  }
}
