import assert from 'node:assert/strict';
import test from 'node:test';
import { closedIssues, problems } from './check-throwaway-specs.mjs';

const check = (change) => problems({ numstat: '', added: [], folders: [], text: '', ...change });

test('it reads the issues that a pull request closes, as GitHub does', () => {
  assert.deepEqual(closedIssues('Closes #12. Fixes: #13, resolved juangcarmona/domusmind#14'), [12, 13, 14]);
  assert.deepEqual(closedIssues('fix https://github.com/juangcarmona/domusmind/issues/15'), [15]);
});

test('a mention, an example or a comment closes nothing', () => {
  assert.deepEqual(closedIssues('Part of #12. See #13. It fixes 3 defects.'), []);
  assert.deepEqual(closedIssues('Write `Closes #12` <!-- Closes #13 -->\n```\nCloses #14\n```'), []);
  assert.deepEqual(closedIssues('Closes another/repository#12'), []);
});

test('the folder of an issue goes with the pull request that closes it', () => {
  const folders = ['issue-12-lists', 'issue-12', 'issue-123-meals', 'other'];
  assert.equal(check({ folders, text: 'Closes #12' }).length, 2);
  assert.deepEqual(check({ folders, text: 'Part of #12' }), []);
});

test('a permanent spec cannot be added or grow, and can shrink', () => {
  const spec = 'openspec/specs/telegram/spec.md';
  assert.equal(check({ numstat: `3\t1\t${spec}\0` }).length, 1);
  assert.equal(check({ numstat: `3\t0\t${spec}\0`, added: [spec] }).length, 1);
  assert.deepEqual(check({ numstat: `1\t3\t${spec}\0` }), []);
});

test('a change can be proposed and cannot be archived', () => {
  assert.deepEqual(check({ added: ['openspec/changes/issue-12-lists/proposal.md'] }), []);
  assert.equal(check({ added: ['openspec/changes/archive/2026-12-30-lists/proposal.md'] }).length, 1);
});
