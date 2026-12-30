import assert from 'node:assert/strict';
import test from 'node:test';
import { accessProblems, hiddenCharacters, legacyLineGrowth, newViolations, removedRefusals } from './check-guardrail-lists.mjs';

const context = { adrExists: (id) => id === 'ADR-0001', activeRuleExists: (id) => id === 'BR-ACTIVE' };
const access = (before, now) => accessProblems(before, now, context);

test('a violation cannot be added, moved to another rule or added with Windows line endings', () => {
  const base = 'rule-a | x | #1 | why';
  assert.deepEqual(newViolations(base, `${base}\r\nrule-a | y | #1 | why\r\n`), ['rule-a | y']);
  assert.deepEqual(newViolations(base, 'rule-b | x | #1 | why'), ['rule-b | x']);
  assert.deepEqual(newViolations(base, 'rule-a | x | #2 | a better reason'), []);
});

test('a product evidence gap cannot be added to the historical comparison baseline', () => {
  const baseline = 'uncited-rule | BR-A | #574 | no test cites the rule';
  assert.deepEqual(newViolations(baseline, `${baseline}\nuncited-rule | BR-B | #595 | newly uncovered`), ['uncited-rule | BR-B']);
  assert.deepEqual(newViolations(baseline, baseline), []);
});

test('a new endpoint declares its audience, and a public one needs an accepted ADR', () => {
  assert.equal(access('', 'GET /x | unreviewed | #1').length, 1);
  assert.equal(access('', 'GET /x | public | asked for in the ticket').length, 1);
  assert.equal(access('', 'GET /x | public | ADR-0001').length, 0);
  assert.equal(access('', 'GET /x | member | BR-A').length, 0);
});

test('a wider audience can cite a previously approved product rule', () => {
  assert.equal(access('GET /x | owner | BR-DRAFT', 'GET /x | member | BR-DRAFT').length, 1);
  assert.equal(access('GET /x | operator | BR-A', 'GET /x | public | BR-ACTIVE').length, 1);
  assert.equal(access('GET /x | owner | BR-ACTIVE', 'GET /x | member | BR-ACTIVE').length, 0);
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

test('legacy tracked C# line growth is reported, including comment and whitespace lines', () => {
  assert.equal(legacyLineGrowth('2\t0\tAuth/A.cs\0'), 2);
});

test('moving lines between files in a slice does not grow the slice', () => {
  assert.equal(legacyLineGrowth([
    '0\t3\tAuth/A.cs',
    '5\t2\tAuth/B.cs',
    '-\t-\tAuth/image.png',
    '3\t0\tAuth/readme.md',
  ].join('\0')), 0);
});

test('Telegram routing refuses natural-language patterns and accepts exact protocol decoding', async () => {
  const { telegramLanguageViolations } = await import('./check-telegram-language-boundary.mjs');
  assert.equal(telegramLanguageViolations('Telegram/Producer.cs', 'Regex.Match(text, "today")').length, 1);
  assert.equal(telegramLanguageViolations('Telegram/Producer.cs', 'text.Contains("today")').length, 1);
  assert.deepEqual(telegramLanguageViolations('Telegram/TelegramDirectCommand.cs',
    'text.EndsWith("@" + username, StringComparison.OrdinalIgnoreCase)'), []);
});
