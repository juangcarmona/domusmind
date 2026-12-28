#!/usr/bin/env node
// Product rules that no other check enforces (#574, P2 and P4):
//   uncited-rule  a business rule of the product model that no test cites
//   drift         a recorded difference between a consumer document and the product model
// What exists today is listed in architecture/known-product-gaps.txt. A new gap fails, and so does an entry that no longer applies.
// A citation shows that a test claims to cover the rule. It cannot show that the test is a good one.
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const TEST_ROOTS = ['tests', 'src/web/app/e2e'];
const GAPS = 'architecture/known-product-gaps.txt';

export function parseGaps(text) {
  return text.split('\n').map((line) => line.trim()).filter((line) => line && !line.startsWith('#')).map((line) => {
    const parts = line.split('|').map((part) => part.trim());
    if (parts.length !== 4 || parts.some((part) => !part) || !/^#\d+$/.test(parts[2])) {
      throw new Error(`Expected 'kind | subject | #issue | reason' but found: ${line}`);
    }
    return `${parts[0]} | ${parts[1]}`;
  });
}

export function uncitedRules(rules, citations) {
  const cited = new Set(citations.filter((citation) => citation.status === 'current').map((citation) => citation.id));
  return rules.filter((rule) => !cited.has(rule)).map((rule) => `uncited-rule | ${rule}`);
}

/** The file a citation speaks for: a sidecar 'x.cs.citations.yml' or 'x.citations.yml' stands next to its test. */
export function testFileOf(source, exists) {
  if (!source.endsWith('.citations.yml')) return source;
  const stem = source.slice(0, -'.citations.yml'.length);
  return [stem, `${stem}.cs`, `${stem}.ts`, `${stem}.e2e.ts`].find(exists);
}

export function holdsTest(text) {
  return /^\s*\[(?:\w*Fact|\w*Theory)\b(?![^\]]*\bSkip\b)/m.test(text) || /^\s*(?:test|it)(?:\.only)?\(/m.test(text);
}

export function driftSubjects(drift) {
  return drift.map((entry) => `drift | ${entry.source} ${entry.ids.map(({ id }) => id).sort().join(' ')}`);
}

export function compare(found, listed) {
  const actual = new Set(found);
  const known = new Set(listed);
  return { added: [...actual].filter((gap) => !known.has(gap)).sort(), resolved: [...known].filter((gap) => !actual.has(gap)).sort() };
}

/** The accepted business rules: everything but the ones the model has deprecated or retired. */
export function currentRules(documents) {
  return documents.map((text) => ({
    id: /^id:\s*"?([A-Z0-9-]+)"?\s*$/m.exec(text)?.[1],
    status: /^status:\s*"?(\w+)"?\s*$/m.exec(text)?.[1],
  })).filter(({ id, status }) => id?.startsWith('BR-') && !['deprecated', 'retired'].includes(status)).map(({ id }) => id);
}

function prodshape(...args) {
  const output = execFileSync('npx', ['--no-install', 'prodshape', ...args, '--format', 'json'], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  return JSON.parse(output);
}

function main() {
  const folder = 'docs/product/model/business-rules';
  const rules = currentRules(readdirSync(folder).filter((name) => name.endsWith('.md')).map((name) => readFileSync(join(folder, name), 'utf8')));
  if (rules.length < 100) throw new Error(`Only ${rules.length} business rules were found; the scan is broken.`);
  const citations = TEST_ROOTS.flatMap((root) => prodshape('citations', 'verify', root).citations);
  const empty = [...new Set(citations.map(({ source }) => source))].filter((source) => {
    const file = testFileOf(source, existsSync);
    return !file || !holdsTest(readFileSync(file, 'utf8'));
  });
  if (empty.length > 0) throw new Error(`These citations stand next to no running test:\n${empty.join('\n')}`);
  if (citations.length < 50) throw new Error(`Only ${citations.length} test citations were found; the scan is broken.`);

  const found = [...uncitedRules(rules, citations), ...driftSubjects(prodshape('drift').drift)];
  if (process.argv.includes('--print')) return void console.log(found.sort().join('\n'));

  const { added, resolved } = compare(found, parseGaps(readFileSync(GAPS, 'utf8')));
  for (const gap of added) console.error(`New gap: ${gap}`);
  for (const gap of resolved) console.error(`No longer a gap, remove it from ${GAPS}: ${gap}`);
  if (added.length + resolved.length > 0) process.exit(1);
  console.log(`${rules.length} business rules and ${found.length} known gaps; nothing new.`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main();
