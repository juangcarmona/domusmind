import assert from 'node:assert/strict';
import test from 'node:test';
import { findings, privateRules } from './check-installation-details.mjs';

const address = (...parts) => parts.join('.');

test('a private address is found and an example address is not', () => {
  assert.equal(findings('a.md', `ok\nhttps://${address(192, 168, 7, 9)}:8443/`).join(), 'a.md:2 has a private address');
  assert.equal(findings('a.md', address(10, 20, 30, 40)).length, 1);
  for (const text of ['192.0.2.10', '10.0.0.2', '172.29.240.10', '127.0.0.1', 'version 1.10.3.4', '110.1.2.3'])
    assert.deepEqual(findings('a.md', text), []);
});

test('a private word is found in any case and never printed', () => {
  const words = privateRules('# a comment\n\\bwatchtower\\b\n');
  assert.deepEqual(findings('a.md', 'It runs on Watchtower.', words), ['a.md:1 has a private word of the installation']);
  assert.deepEqual(findings('a.md', 'It runs on watchtowers.', words), []);
});
