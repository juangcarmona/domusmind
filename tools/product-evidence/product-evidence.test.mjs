import assert from 'node:assert/strict';
import test from 'node:test';
import { comparisonBody, resultsText, withResults } from './comment.mjs';
import { compareMaps, render, summarize } from './compare.mjs';
import { changedArtifacts, relations, render as renderCoverage, useCaseRow, useCasesOf } from './coverage.mjs';
import { citedTests, declaredTests, evidenceDocument, levelOf, outcomeOf, parseSidecar, parseTrx } from './evidence.mjs';

const digest = `sha256:${'a'.repeat(64)}`;
const run = { provider: 'p', runId: '1', revision: 'b'.repeat(40) };

test('only citations of an example or of one scenario become evidence', () => {
  const citations = parseSidecar(`citations:\n  - id: SB-ONE\n    digest: ${digest}\n  - id: FR-WHOLE\n    digest: ${digest}\n  - id: FR-PART\n    digest: ${digest}\n    anchor: first\n`);
  const rows = citedTests([{ file: 'a.e2e.ts', level: 'end-to-end', citations }], () => [{ status: 'passed' }]);
  assert.equal(rows[0].citations.length, 3);
  assert.deepEqual(evidenceDocument(rows, run).results, [{
    'test-id': 'a.e2e.ts', level: 'end-to-end', outcome: 'passed',
    citations: [{ id: 'SB-ONE', digest }, { id: 'FR-PART', digest, anchor: 'first' }],
  }]);
});

test('a file passes only when all its tests passed', () => {
  const statuses = (...names) => names.map((status) => ({ status }));
  assert.equal(outcomeOf(statuses('passed', 'passed')), 'passed');
  assert.equal(outcomeOf(statuses('passed', 'failed', 'skipped')), 'failed');
  assert.equal(outcomeOf(statuses('passed', 'skipped')), 'inconclusive');
});

test('a file that did not run gives no evidence', () => {
  const rows = citedTests([{ file: 'a.cs', level: 'domain', citations: [{ id: 'SB-ONE', digest }] }], () => []);
  assert.deepEqual(rows, []);
  assert.equal(evidenceDocument(rows, run), null);
});

test('a .trx file gives the class, the method and the outcome of every case', () => {
  const unit = (id, name) => `<UnitTest name="shown &quot;name&quot;" id="${id}"><Execution id="x" /><TestMethod codeBase="c" className="N.Tests" name="${name}" /></UnitTest>`;
  const result = (id, outcome) => `<UnitTestResult executionId="x" testId="${id}" testName="shown" outcome="${outcome}" />`;
  assert.deepEqual(parseTrx(`<Results>${result('1', 'Passed')}${result('2', 'Failed')}${result('3', 'NotExecuted')}</Results>${unit('1', 'Works')}${unit('2', 'Case(value: 1)')}${unit('3', 'Skipped')}`), [
    { class: 'N.Tests', method: 'Works', status: 'passed' },
    { class: 'N.Tests', method: 'Case', status: 'failed' },
    { class: 'N.Tests', method: 'Skipped', status: 'inconclusive' },
  ]);
});

test('a partial class owns only the methods of its own file', () => {
  const { classes, methods } = declaredTests('namespace N.Tests;\npublic sealed partial class ListTests\n{\n    [Fact]\n    public async Task Works() { }\n    [Fact]\n    public void Also() { }\n}');
  assert.deepEqual([...classes], ['N.Tests.ListTests']);
  assert.deepEqual([...methods], ['Works', 'Also']);
});

test('the level comes from the project, except for the behaviours checked through the API', () => {
  assert.equal(levelOf('tests/backend/DomusMind.Domain.Tests/Lists/ListTests.cs'), 'domain');
  assert.equal(levelOf('tests/backend/DomusMind.Api.Tests/Platform/HomeTests.cs'), 'integration');
  assert.equal(levelOf('tests/backend/DomusMind.Api.Tests/Lists/Behaviours/ListItemBehaviours.cs'), 'end-to-end');
});

const edges = [
  { from: 'UC-A', kind: 'governed-by', to: 'BR-A' }, { from: 'SB-A', kind: 'illustrates', to: 'UC-A' }, { from: 'SB-B', kind: 'illustrates', to: 'BR-A' },
  { from: 'FR-A', kind: 'derived-from', to: 'UC-A' }, { from: 'FR-A', kind: 'verification[].scenario-ref', to: 'SB-B' }, { from: 'UC-B', kind: 'uses-terms', to: 'TERM-A' },
];

test('a rule, a requirement and a behaviour lead to their use case', () => {
  const related = relations(edges);
  for (const id of ['UC-A', 'BR-A', 'FR-A', 'SB-A', 'SB-B']) assert.deepEqual(useCasesOf(id, related), ['UC-A'], id);
  assert.deepEqual(useCasesOf('TERM-A', related), []);
});

test('a use case counts its behaviours and rules once', () => {
  const row = useCaseRow('UC-A', relations(edges), {
    live: () => true, tested: (id) => id === 'SB-A', decided: (id) => id === 'BR-A', state: (id) => ({ 'SB-A': 'passing', 'SB-B': 'no-evidence' })[id],
  });
  assert.deepEqual(row, { id: 'UC-A', behaviours: 2, tested: 1, passing: 1, failing: 0, stale: 0, rules: 1, decided: 1, testedRules: 0 });
});

test('a pull request touches what it defines and what its files cite, but not what a document cites', () => {
  const nodes = [{ id: 'BR-A', path: 'docs/product/model/br-a.md' }];
  const citations = [
    { id: 'UC-A', citations: [{ file: 'src/a.cs', sidecar: 'src/a.cs.citations.yml', group: 'code' }] },
    { id: 'UC-B', citations: [{ file: 'docs/b.md', group: 'documents' }] },
  ];
  const files = ['docs/product/model/br-a.md', 'src/a.cs', 'docs/b.md', 'docs/product/changes/active/chg/proposed/x.md'];
  const { defined, cited } = changedArtifacts(files, nodes, citations, () => ['FR-NEW']);
  assert.deepEqual([...defined], ['BR-A', 'FR-NEW']);
  assert.deepEqual([...cited], ['UC-A']);
});

test('the report says when results are missing', () => {
  const text = renderCoverage({
    rows: [], title: String, review: [], overall: { behaviours: 2, tested: 0, passing: 0, failing: 0, stale: 0 },
    sources: [{ name: 'Backend tests', note: '**no results**.' }],
  });
  assert.match(text, /changes no use case/);
  assert.match(text, /Backend tests: \*\*no results\*\*/);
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
  assert.match(text, /\| Stale citations \| 1 \| 1 \| = \|/);
});

test('results fill in the comment of the same commit only', () => {
  const body = comparisonBody('## Product changes\n', 'https://example.test/a', 'c'.repeat(40));
  const text = resultsText('### Coverage of the use cases touched\n\n| UC-A |\n', 'https://example.test/b');
  const filled = withResults(body, text, 'c'.repeat(40));
  assert.match(filled, /\| UC-A \|/);
  assert.doesNotMatch(filled, /Waiting for/);
  assert.equal(withResults(filled, text, 'c'.repeat(40)), filled);
  assert.equal(withResults(body, text, 'd'.repeat(40)), null);
});

test('a comparison too long for a comment is cut and leaves room for the results', () => {
  const body = comparisonBody('| row |\n'.repeat(20_000), 'https://example.test/a', 'c'.repeat(40));
  assert.ok(body.length < 46_000);
  assert.match(body, /too long for a comment/);
  assert.match(body, /Waiting for the browser and backend tests/);
});
