#!/usr/bin/env node
// Says how well the use cases that a pull request touches are tested, and which tests to review.
//   coverage.mjs <folder> <changed-files.txt> <output.md>
// The folder holds graph.json, citations.json and coverage.json from ProductShape, and the tests-*.json of evidence.mjs.
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROWS = 25;
const TESTS = 40;
const LIVE = ['active', 'draft'];
const safe = (text) => String(text).replaceAll('|', '\\|').replaceAll('<', '&lt;').replaceAll('@', '@\u200b');

/** What a pull request changes: artifacts of the model or proposed ones, and artifacts that its changed files cite. */
export function changedArtifacts(files, nodes, citations, readProposed) {
  const byPath = new Map(nodes.map(({ id, path }) => [path, id]));
  const defined = new Set();
  const cited = new Set();
  for (const file of files) {
    if (byPath.has(file)) defined.add(byPath.get(file));
    else if (/^docs\/product\/changes\/active\/.+\/proposed\/.+\.md$/.test(file)) for (const id of readProposed(file)) defined.add(id);
  }
  const changed = new Set(files);
  for (const { id, citations: places } of citations) {
    if (places.some(({ file, sidecar, group }) => group !== 'documents' && (changed.has(file) || changed.has(sidecar)))) cited.add(id);
  }
  return { defined, cited };
}

/** The use cases, rules, requirements and behaviours that belong together, one step apart. */
export function relations(edges) {
  const index = new Map();
  const add = (from, kind, to) => {
    const key = `${from} ${kind}`;
    index.set(key, (index.get(key) ?? new Set()).add(to));
  };
  for (const { from, kind, to } of edges) { add(from, kind, to); add(to, `< ${kind}`, from); }
  return (id, kind) => [...index.get(`${id} ${kind}`) ?? []];
}

export function useCasesOf(id, related) {
  if (id.startsWith('UC-')) return [id];
  const direct = [...related(id, '< governed-by'), ...related(id, 'illustrates'), ...related(id, 'derived-from'), ...related(id, 'applies-to')]
    .filter((other) => other.startsWith('UC-'));
  const requirements = [...related(id, '< verification[].scenario-ref'), ...related(id, '< derived-from')];
  return [...new Set([...direct, ...requirements.flatMap((requirement) => related(requirement, 'derived-from')).filter((other) => other.startsWith('UC-'))])];
}

export function useCaseRow(id, related, { live, tested, state, decided }) {
  const requirements = related(id, '< derived-from');
  const behaviours = [...new Set([...related(id, '< illustrates'), ...requirements.flatMap((requirement) => related(requirement, 'verification[].scenario-ref'))])]
    .filter((other) => other.startsWith('SB-') && live(other));
  const rules = related(id, 'governed-by').filter(live);
  const count = (wanted) => behaviours.filter((behaviour) => state(behaviour) === wanted).length;
  return {
    id, behaviours: behaviours.length, tested: behaviours.filter(tested).length,
    passing: count('passing'), failing: count('failing'), stale: count('outdated'),
    rules: rules.length, decided: rules.filter(decided).length, testedRules: rules.filter(tested).length,
  };
}

export function render({ rows, title, review, overall, sources }) {
  const lines = ['### Coverage of the use cases touched', ''];
  if (rows.length === 0) lines.push('This pull request changes no use case, and no artifact or citing file related to one.');
  else {
    lines.push('| Use case | Behaviours | Cited by a test | Passing | Failing | Stale | Rules cited in code | Rules cited by a test |',
      '| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |');
    for (const row of rows.slice(0, ROWS)) {
      lines.push(`| \`${row.id}\` ${safe(title(row.id))} | ${row.behaviours} | ${row.tested} | ${row.passing} | ${row.failing} | ${row.stale} | ${row.decided} of ${row.rules} | ${row.testedRules} of ${row.rules} |`);
    }
    if (rows.length > ROWS) lines.push('', `And ${rows.length - ROWS} more. The run summary has all of them.`);
  }
  lines.push('', '### Tests to review', '');
  if (review.length === 0) lines.push('No test cites an artifact that this pull request changes. That is a gap, not a pass, when it changes one.');
  else {
    lines.push('They cite an artifact that this pull request changes.', '', '| Test | Cites | Result |', '| --- | --- | --- |');
    for (const { file, ids, outcome } of review.slice(0, TESTS)) lines.push(`| \`${file}\` | ${ids.map((id) => `\`${id}\``).join(', ')} | ${outcome ?? 'not run here'} |`);
    if (review.length > TESTS) lines.push('', `And ${review.length - TESTS} more.`);
  }
  lines.push('', '### Whole product', '', `Tests cite ${overall.tested} of ${overall.behaviours} Structured Behaviours, and ${overall.passing} pass. ${overall.failing} fail and ${overall.stale} have only stale results.`, '');
  for (const { name, note } of sources) lines.push(`- ${name}: ${note}`);
  lines.push('', 'A passing test shows that it cites the behaviour and passed. It does not show that the test is a good one.');
  return `${lines.join('\n')}\n`;
}

function main([folder, changedFile, output]) {
  const read = (name) => JSON.parse(readFileSync(join(folder, name), 'utf8'));
  const { nodes, edges } = read('graph.json');
  const citations = read('citations.json').artifacts;
  const report = read('coverage.json');
  const files = readFileSync(changedFile, 'utf8').split('\n').filter(Boolean);
  const node = new Map(nodes.map((item) => [item.id, item]));
  const live = (id) => LIVE.includes(node.get(id)?.status);
  const places = new Map(citations.map((artifact) => [artifact.id, artifact.citations]));
  const citedIn = (group) => (id) => (places.get(id) ?? []).some((place) => place.group === group && place.status === 'current');
  const states = new Map(report.entries.filter(({ form }) => form === 'structured-behaviour').map(({ artifact, state }) => [artifact, state]));
  const facts = { live, tested: citedIn('tests'), decided: citedIn('code'), state: (id) => states.get(id) };
  const related = relations(edges);

  const { defined, cited } = changedArtifacts(files, nodes, citations,
    (file) => existsSync(file) ? [/^id:\s*"?([A-Z0-9-]+)/m.exec(readFileSync(file, 'utf8'))?.[1]].filter(Boolean) : []);
  const useCases = [...new Set([...defined, ...cited].flatMap((id) => useCasesOf(id, related)))].filter(live).sort();

  const runs = ['browser', 'backend'].map((name) => ({ name, run: existsSync(join(folder, `tests-${name}.json`)) ? read(`tests-${name}.json`) : null }));
  const outcomes = new Map(runs.flatMap(({ run }) => run?.tests ?? []).map(({ file, outcome }) => [file, outcome]));
  const review = new Map();
  for (const id of defined) {
    for (const { file, group } of places.get(id) ?? []) if (group === 'tests') review.set(file, [...review.get(file) ?? [], id]);
  }
  const behaviours = nodes.filter(({ type, id }) => type === 'structured-behaviour' && live(id)).map(({ id }) => id);
  const count = (state) => behaviours.filter((id) => states.get(id) === state).length;

  writeFileSync(output, render({
    rows: useCases.map((id) => useCaseRow(id, related, facts)),
    title: (id) => node.get(id)?.title ?? id,
    review: [...review].map(([file, ids]) => ({ file, ids: [...new Set(ids)].sort(), outcome: outcomes.get(file) })).sort((a, b) => a.file.localeCompare(b.file)),
    overall: { behaviours: behaviours.length, tested: behaviours.filter(facts.tested).length, passing: count('passing'), failing: count('failing'), stale: count('outdated') },
    sources: runs.map(({ name, run }) => ({
      name: name === 'browser' ? 'Browser tests' : 'Backend tests',
      note: !run ? '**no results**. Their behaviours count as not passing.'
        : run.revision === process.env.GITHUB_SHA ? 'results of this commit.'
        : `results of commit \`${run.revision.slice(0, 12)}\`, not of this one.`,
    })),
  }));
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
