import assert from 'node:assert/strict';
import test from 'node:test';
import { comparisonBody, resultsText, withResults } from './comment.mjs';
import { compareMaps, render, summarize } from './compare.mjs';
import { buildEvidence, outcomeOf, parseSidecar } from './evidence.mjs';

const digest = `sha256:${'a'.repeat(64)}`;
const report = (tests) => ({ metadata: { runId: '1', commitSha: 'b'.repeat(40) }, tests });

test('only citations of an example or of one scenario become evidence', () => {
  const citations = parseSidecar(`citations:\n  - id: SB-ONE\n    digest: ${digest}\n  - id: FR-WHOLE\n    digest: ${digest}\n  - id: FR-PART\n    digest: ${digest}\n    anchor: first\n`);
  const { document, broad } = buildEvidence(report([{ title: 'a.e2e.ts › works', status: 'passed' }]), new Map([['a.e2e.ts', citations]]));
  assert.equal(broad, 1);
  assert.deepEqual(document.results, [{
    'test-id': 'src/web/app/e2e/a.e2e.ts', level: 'end-to-end', outcome: 'passed',
    citations: [{ id: 'SB-ONE', digest }, { id: 'FR-PART', digest, anchor: 'first' }],
  }]);
});

test('a file passes only when all its journeys passed', () => {
  const statuses = (...names) => names.map((status) => ({ status }));
  assert.equal(outcomeOf(statuses('passed', 'passed')), 'passed');
  assert.equal(outcomeOf(statuses('passed', 'failed', 'skipped')), 'failed');
  assert.equal(outcomeOf(statuses('passed', 'skipped')), 'inconclusive');
});

test('a file that did not run gives no evidence', () => {
  const sidecars = new Map([['a.e2e.ts', [{ id: 'SB-ONE', digest }]]]);
  assert.equal(buildEvidence(report([{ title: 'b.e2e.ts › works', status: 'passed' }]), sidecars).document, null);
});

const artifact = (id, value, title = id) => [id, { id, title, digest: value }];

test('the comparison separates accepted changes from proposed ones', () => {
  const model = compareMaps(new Map([artifact('BR-A', 1), artifact('BR-B', 1)]), new Map([artifact('BR-A', 2), artifact('BR-C', 1, 'New | @someone')]));
  const coverage = summarize({ artifacts: [{ id: 'BR-A', citations: [
    { file: 'x.md', group: 'documents', status: 'stale' }, { file: 'x.md', group: 'documents', status: 'current' }, { file: 't.cs', group: 'tests', status: 'current' },
  ] }] });
  const change = { id: 'CHG-X', title: 'A change', status: 'draft', digest: 'x', operations: { add: [], modify: ['BR-A'], remove: [] }, proposed: new Map([artifact('BR-A', 3, 'Proposed title')]) };
  const text = render({ model, changes: compareMaps(new Map(), new Map([['CHG-X', change]])), base: coverage, head: coverage });
  assert.match(text, /\| `BR-A` \| BR-A \| Changed \| 1 \| 0 \| 1 \|/);
  assert.match(text, /\| `BR-B` \| BR-B \| Removed \| 0 \| 0 \| 0 \|/);
  assert.match(text, /New \\\| @\u200bsomeone/);
  assert.match(text, /\| `BR-A` \| Proposed title \| Modifies \| 1 \| 0 \| 1 \|/);
  assert.match(text, /\| Outdated citations \| 1 \| 1 \| = \|/);
});

test('results fill in the comment of the same commit only', () => {
  const body = comparisonBody('## Product changes\n', 'https://example.test/a', 'c'.repeat(40));
  const text = resultsText({ summary: { active: { entries: 2, states: { passing: 1, failing: 0, outdated: 0, 'no-evidence': 1 } } },
    entries: [{ artifact: 'SB-ONE', title: 'One', form: 'structured-behaviour', state: 'passing' }] }, 'https://example.test/b');
  const filled = withResults(body, text, 'c'.repeat(40));
  assert.match(filled, /\| active \| 2 \| 1 \| 0 \| 0 \| 1 \|/);
  assert.doesNotMatch(filled, /Waiting for the browser journeys/);
  assert.equal(withResults(filled, text, 'c'.repeat(40)), filled);
  assert.equal(withResults(body, text, 'd'.repeat(40)), null);
});

test('a comparison too long for a comment is cut and says so', () => {
  const body = comparisonBody('| row |\n'.repeat(20_000), 'https://example.test/a', 'c'.repeat(40));
  assert.ok(body.length < 65_536);
  assert.match(body, /too long for a comment/);
  assert.match(body, /Recorded test results/);
});
