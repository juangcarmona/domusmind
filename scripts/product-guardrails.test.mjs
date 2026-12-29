import assert from 'node:assert/strict';
import test from 'node:test';
import { compare, currentRules, driftSubjects, holdsTest, parseGaps, testFileOf, uncitedRules } from './product-guardrails.mjs';

test('a rule without a current test citation is a gap', () => {
  const citations = [{ id: 'BR-A', status: 'current' }, { id: 'BR-B', status: 'stale' }];
  assert.deepEqual(uncitedRules(['BR-A', 'BR-B', 'BR-C'], citations), ['uncited-rule | BR-B', 'uncited-rule | BR-C']);
});

test('only current citations with an eligible running test count as coverage', () => {
  const citations = [
    { id: 'BR-MISSING', status: 'current', source: 'missing.citations.yml' },
    { id: 'BR-SKIPPED', status: 'current', source: 'skipped.citations.yml' },
    { id: 'BR-RUNNING', status: 'current', source: 'running.citations.yml' },
  ];
  const testFiles = new Map([
    ['skipped.cs', '[Fact(Skip = "not run")]'],
    ['running.cs', '[Fact]\npublic void CoversRule() {}'],
  ]);
  const exists = (file) => testFiles.has(file);
  const eligible = ({ source }) => {
    const file = testFileOf(source, exists);
    return Boolean(file && holdsTest(testFiles.get(file)));
  };

  assert.deepEqual(
    uncitedRules(citations.map(({ id }) => id), citations, eligible),
    ['uncited-rule | BR-MISSING', 'uncited-rule | BR-SKIPPED'],
  );
});

test('a new gap and a resolved one are both reported', () => {
  assert.deepEqual(compare(['new', 'old'], ['old', 'gone']), { added: ['new'], resolved: ['gone'] });
});

test('drift is identified by its document and rules, not by a line number that moves', () => {
  const entry = { source: 'openspec/specs/x/spec.md', line: 3, ids: [{ id: 'BR-B' }, { id: 'BR-A' }] };
  assert.deepEqual(driftSubjects([entry]), driftSubjects([{ ...entry, line: 90 }]));
  assert.notDeepEqual(driftSubjects([entry]), driftSubjects([{ ...entry, ids: [{ id: 'BR-A' }] }]));
});

test('deprecated rules are left out and draft ones are not', () => {
  const rule = (id, status) => `---\nid: ${id}\nstatus: ${status}\n---\n`;
  assert.deepEqual(currentRules([rule('BR-A', 'active'), rule('"BR-B"', '"draft"'), rule('BR-C', 'deprecated')]), ['BR-A', 'BR-B']);
});

test('an entry needs an issue and a reason', () => {
  assert.throws(() => parseGaps('uncited-rule | BR-A | later | reason'));
  assert.throws(() => parseGaps('uncited-rule | BR-A | #1 |'));
  assert.deepEqual(parseGaps('# note\nuncited-rule | BR-A | #1 | reason'), ['uncited-rule | BR-A']);
});

test('a citation stands next to a test that runs', () => {
  assert.equal(testFileOf('a/XTests.citations.yml', (file) => file === 'a/XTests.cs'), 'a/XTests.cs');
  assert.equal(testFileOf('a/XTests.cs.citations.yml', () => false), undefined);
  assert.equal(holdsTest('// gone'), false);
  assert.equal(holdsTest('    [Fact(Skip = "flaky")]'), false);
  assert.equal(holdsTest('    [Theory]'), true);
  assert.equal(holdsTest("test('x', async () => {"), true);
});
