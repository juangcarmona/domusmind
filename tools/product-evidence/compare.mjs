#!/usr/bin/env node
// Compares the product definition of two checkouts and writes the result as Markdown.
//   node tools/product-evidence/compare.mjs <base-root> <head-root> <output.md>
// Both sides are read with the ProductShape of the current checkout, so a tool upgrade is not reported as a change.
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { closeSync, existsSync, mkdtempSync, openSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const MODEL = 'docs/product/model';
const LIVE = 'docs/product/changes/active';
const GROUPS = ['documents', 'code', 'tests'];

const field = (text, name) => new RegExp(`^${name}:\\s*["']?(.*?)["']?\\s*$`, 'm').exec(text)?.[1];
const safe = (text) => String(text).replaceAll('|', '\\|').replaceAll('<', '&lt;').replaceAll('@', '@\u200b');
const count = (n, one, many = `${one}s`) => `${n} ${n === 1 ? one : many}`;

function markdownFiles(folder) {
  if (!existsSync(folder)) return [];
  return readdirSync(folder, { recursive: true }).filter((name) => name.endsWith('.md')).map((name) => join(folder, name));
}

export function readArtifacts(folder) {
  const artifacts = new Map();
  for (const file of markdownFiles(folder)) {
    const text = readFileSync(file, 'utf8');
    const id = field(text, 'id');
    if (id) artifacts.set(id, { id, title: field(text, 'title') ?? id, status: field(text, 'status'), digest: createHash('sha256').update(text).digest('hex') });
  }
  return artifacts;
}

/** The live Product Changes: what each one would add, modify or remove. */
export function readChanges(root) {
  const changes = new Map();
  const folder = join(root, LIVE);
  if (!existsSync(folder)) return changes;
  for (const entry of readdirSync(folder, { withFileTypes: true }).filter((item) => item.isDirectory())) {
    const file = join(folder, entry.name, 'change.md');
    if (!existsSync(file)) continue;
    const text = readFileSync(file, 'utf8');
    const operations = {};
    for (const name of ['add', 'modify', 'remove']) {
      operations[name] = (new RegExp(`^  ${name}:[^\\n]*\\n((?:    - .*\\n)*)`, 'm').exec(text)?.[1] ?? '')
        .split('\n').map((line) => line.replace(/^\s*-\s*|["']/g, '').trim()).filter(Boolean);
    }
    const proposed = readArtifacts(join(folder, entry.name, 'proposed'));
    const digest = [text, ...[...proposed.values()].map((artifact) => `${artifact.id}${artifact.digest}`).sort()].join('\n');
    changes.set(field(text, 'id'), { id: field(text, 'id'), title: field(text, 'title'), status: field(text, 'status'), operations, proposed, digest });
  }
  return changes;
}

export function compareMaps(base, head) {
  return {
    added: [...head.values()].filter(({ id }) => !base.has(id)),
    changed: [...head.values()].filter(({ id, digest }) => base.has(id) && base.get(id).digest !== digest),
    removed: [...base.values()].filter(({ id }) => !head.has(id)),
  };
}

/** How many files of each kind cite an artifact, and how many citations point at an older version of it. */
export function summarize(coverage) {
  const cited = new Map();
  const totals = { artifacts: coverage.artifacts.length, cited: 0, tested: 0, stale: 0 };
  for (const { id, citations } of coverage.artifacts) {
    const files = Object.fromEntries(GROUPS.map((group) => [group, new Set(citations.filter((c) => c.group === group).map((c) => c.file)).size]));
    cited.set(id, files);
    totals.cited += citations.length > 0 ? 1 : 0;
    totals.tested += citations.some((c) => c.group === 'tests' && c.status === 'current') ? 1 : 0;
    totals.stale += citations.filter((c) => c.status !== 'current').length;
  }
  return { cited, totals };
}

function delta(before, after) {
  const difference = after - before;
  return difference === 0 ? '=' : difference > 0 ? `+${difference}` : `${difference}`;
}

export function render({ model, changes, base, head }) {
  const files = (id) => GROUPS.map((group) => head.cited.get(id)?.[group] ?? 0).join(' | ');
  const header = '| Artifact | Title | Effect | Documents | Code | Tests |\n| --- | --- | --- | ---: | ---: | ---: |';
  const lines = ['## Product changes', '', '### Accepted model', ''];
  const rows = [['Added', model.added], ['Changed', model.changed], ['Removed', model.removed]]
    .flatMap(([effect, items]) => items.map(({ id, title }) => `| \`${id}\` | ${safe(title)} | ${effect} | ${files(id)} |`));
  if (rows.length === 0) lines.push('This pull request does not change the accepted model.');
  else lines.push(header, ...rows);

  for (const change of [...changes.added, ...changes.changed]) {
    const { add, modify, remove } = change.operations;
    lines.push('', `### Proposed: ${safe(change.title)}`, '', `\`${change.id}\`, status **${safe(change.status)}**. It is not part of the accepted model until it is approved and applied.`, '', header);
    for (const [effect, ids] of [['Adds', add], ['Modifies', modify], ['Removes', remove]]) {
      for (const id of ids) lines.push(`| \`${id}\` | ${safe(change.proposed.get(id)?.title ?? id)} | ${effect} | ${files(id)} |`);
    }
  }
  for (const change of changes.removed) lines.push('', `\`${change.id}\` is no longer a live Product Change.`);

  lines.push('', 'The last three columns count the files that cite each artifact today. Read them before you implement the change. Uncited code is not listed.');
  lines.push('', '### Citations', '', '| | Base | This pull request | Difference |', '| --- | ---: | ---: | ---: |');
  for (const [label, name] of [
    ['Use cases, requirements, rules and examples', 'artifacts'], ['Cited anywhere', 'cited'],
    ['Cited by a test', 'tested'], ['Outdated citations', 'stale'],
  ]) lines.push(`| ${label} | ${base.totals[name]} | ${head.totals[name]} | ${delta(base.totals[name], head.totals[name])} |`);
  lines.push('', `A citation shows what a file says it covers. It does not show that the behaviour is implemented. ${count(head.totals.artifacts - head.totals.cited, 'artifact has', 'artifacts have')} no citation.`);
  return `${lines.join('\n')}\n`;
}

/** ProductShape 0.30.0 cuts its output when it is read through a pipe, so it goes to a file. */
function coverage(root) {
  const folder = mkdtempSync(join(tmpdir(), 'product-coverage-'));
  const file = join(folder, 'coverage.json');
  const output = openSync(file, 'w');
  try {
    const result = spawnSync('npx', ['--no-install', 'prodshape', 'citations', 'coverage', '--format', 'json', '--root', root],
      { encoding: 'utf8', stdio: ['ignore', output, 'pipe'] });
    if (result.error) throw result.error;
    if (result.status !== 0) throw new Error(`Citation coverage of ${root} failed: ${result.stderr}`);
    return JSON.parse(readFileSync(file, 'utf8'));
  } finally {
    closeSync(output);
    rmSync(folder, { recursive: true, force: true });
  }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [baseRoot, headRoot, output] = process.argv.slice(2).map((path) => resolve(path));
  writeFileSync(output, render({
    model: compareMaps(readArtifacts(join(baseRoot, MODEL)), readArtifacts(join(headRoot, MODEL))),
    changes: compareMaps(readChanges(baseRoot), readChanges(headRoot)),
    base: summarize(coverage(baseRoot)),
    head: summarize(coverage(headRoot)),
  }));
}
