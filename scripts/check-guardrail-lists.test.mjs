import assert from 'node:assert/strict';
import test from 'node:test';
import { accessProblems, hiddenCharacters, newGaps, newViolations, removedRefusals } from './check-guardrail-lists.mjs';

const context = { adrExists: (id) => id === 'ADR-0001', ruleChanged: (id) => id === 'BR-CHANGED' };
const access = (before, now) => accessProblems(before, now, context);

test('a violation cannot be added, moved to another rule or added with Windows line endings', () => {
  const base = 'rule-a | x | #1 | why';
  assert.deepEqual(newViolations(base, `${base}\r\nrule-a | y | #1 | why\r\n`), ['rule-a | y']);
  assert.deepEqual(newViolations(base, 'rule-b | x | #1 | why'), ['rule-b | x']);
  assert.deepEqual(newViolations(base, 'rule-a | x | #2 | a better reason'), []);
});

test('only a rule that the base does not have may start as a gap', () => {
  const isNew = (id) => id === 'BR-NEW';
  assert.deepEqual(newGaps('', 'uncited-rule | BR-NEW | #1 | w\nuncited-rule | BR-OLD | #1 | w\ndrift | BR-NEW | #1 | w', isNew), ['uncited-rule | BR-OLD', 'drift | BR-NEW']);
});

test('a new endpoint declares its audience, and a public one needs an accepted ADR', () => {
  assert.equal(access('', 'GET /x | unreviewed | #1').length, 1);
  assert.equal(access('', 'GET /x | public | asked for in the ticket').length, 1);
  assert.equal(access('', 'GET /x | public | ADR-0001').length, 0);
  assert.equal(access('', 'GET /x | member | BR-A').length, 0);
});

test('an audience is widened only together with its rule', () => {
  assert.equal(access('GET /x | owner | BR-A', 'GET /x | member | BR-A').length, 1);
  assert.equal(access('GET /x | operator | BR-A', 'GET /x | public | BR-CHANGED').length, 1);
  assert.equal(access('GET /x | owner | BR-A', 'GET /x | member | BR-CHANGED').length, 0);
  assert.equal(access('GET /x | unreviewed | #1', 'GET /x | member | BR-A').length, 0);
  assert.equal(access('GET /x | member | BR-A', 'GET /x | owner | BR-A').length, 0);
});

test('a tested refusal stays while its endpoint exists', () => {
  const base = 'GET /x/{id:guid}: a child\nGET /gone: a child';
  assert.deepEqual(removedRefusals(base, '', new Set(['GET /x/{id:guid}'])), ['GET /x/{id:guid}: a child']);
});

test('a character that looks like a space is found', () => {
  assert.equal(hiddenCharacters('GET /x | \u00a0unreviewed | #1\nGET /y | member | BR-A').length, 1);
});
