#!/usr/bin/env node
import { checkTelegramLanguageBoundary } from './check-telegram-language-boundary.mjs';
// Compares the guardrail lists with the base ref (#574). The tests prove that each list equals what they find today; this adds the
// half that needs history, so that a violation cannot be excused by listing it and a protection cannot be removed unseen.
//   known-violations.txt     no violation may be added
//   known-product-gaps.txt   no evidence gap may be added to the historical comparison baseline
//   endpoint-access.txt      nothing new may be unreviewed; a public endpoint cites an accepted ADR; an audience may be widened
//                            only when an active product rule supports it
//   refusal-cases.txt        no tested refusal may be removed while its endpoint exists
// Usage: scripts/check-guardrail-lists.mjs [base-ref]   (default: origin/main)
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const ADRS = 'docs/architecture/09-architecture-decisions';
const RULES = 'docs/product/model/business-rules';
const LISTS = ['known-violations.txt', 'known-product-gaps.txt', 'endpoint-access.txt', 'refusal-cases.txt'];
// How far an audience reaches. Two audiences of the same reach replace each other freely.
const REACH = { agent: 1, operator: 1, owner: 1, manager: 1, 'by-rule': 1, member: 2, unreviewed: 3, public: 4 };

export function rows(text) {
  return text.split(/\r?\n/).map((line) => line.trim()).filter((line) => line && !line.startsWith('#'))
    .map((line) => line.split('|').map((part) => part.trim()));
}

export function hiddenCharacters(text) {
  return text.split(/\r?\n/).filter((line) => /[^\t\x20-\x7e]/.test(line));
}

const key = ([first, second]) => `${first} | ${second}`;
const addedKeys = (base, now) => {
  const known = new Set(rows(base).map(key));
  return [...new Set(rows(now).map(key))].filter((entry) => !known.has(entry));
};

export const newViolations = (base, now) => addedKeys(base, now);

export function accessProblems(base, now, { adrExists, activeRuleExists }) {
  const before = new Map(rows(base).map(([endpoint, audience]) => [endpoint, audience]));
  return rows(now).flatMap(([endpoint, audience, source]) => {
    const previous = before.get(endpoint);
    if (previous === audience) return [];
    if (audience === 'unreviewed') return [`${endpoint} must declare who may call it`];
    if (audience === 'public') return adrExists(source) ? [] : [`${endpoint} is public without an accepted ADR as its source`];
    if (previous && REACH[audience] > REACH[previous] && !activeRuleExists(source)) {
      return [`${endpoint} is widened from ${previous} to ${audience} without an active product rule as its source`];
    }
    return [];
  });
}

export function removedRefusals(base, now, endpoints) {
  const kept = new Set(rows(now).map((row) => row.join(' | ')));
  return rows(base).map((row) => row.join(' | ')).filter((refusal) => !kept.has(refusal) && endpoints.has(refusal.slice(0, refusal.lastIndexOf(': '))));
}

// Legacy command code is allowed to remain in these directories, but cannot grow while it is being moved.
// Count tracked C# line deltas (including comments and whitespace); the unmoved-source guard rejects new files.
export function legacyLineGrowth(numstat) {
  let net = 0;
  for (const line of numstat.split('\0')) {
    const change = /^(\d+)\t(\d+)\t[\s\S]+\.cs$/.exec(line);
    if (change) net += Number(change[1]) - Number(change[2]);
  }
  return Math.max(0, net);
}

function main() {
  const base = process.argv[2] ?? 'origin/main';
  const git = (...args) => execFileSync('git', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: 64 * 1024 * 1024 });
  git('rev-parse', '--verify', `${base}^{commit}`);
  const baseFiles = new Set(git('ls-tree', '-r', '--name-only', base, '--', 'architecture', RULES).split('\n'));
  const ruleFile = (id) => `${RULES}/${id.toLowerCase()}.md`;
  const now = Object.fromEntries(LISTS.map((name) => [name, readFileSync(`architecture/${name}`, 'utf8')]));
  const adrExists = (id) => /^ADR-\d{4}$/.test(id) && readdirSync(ADRS).some((name) => name.startsWith(`${id}-`)
    && /^status:\s*"?Accepted"?\s*$/m.test(readFileSync(`${ADRS}/${name}`, 'utf8')));
  const activeRuleExists = (id) => /^BR-[A-Z0-9-]+$/.test(id) && existsSync(ruleFile(id))
    && /^status:\s*"?active"?\s*$/m.test(readFileSync(ruleFile(id), 'utf8').split(/^---\s*$/m)[1] ?? '');

  const problems = LISTS.flatMap((name) => hiddenCharacters(now[name]).map((line) => `${name} has a character that is not plain text: ${line}`));
  for (const slice of ['Auth', 'Chats/Telegram']) {
    const path = `src/backend/DomusMind.Application/Features/${slice}`;
    const growth = legacyLineGrowth(git('diff', '--numstat', '-z', '--no-renames', base, '--', path));
    if (growth > 0) problems.push(`legacy source grew by ${growth} tracked C# line(s): ${path}`);
  }
  for (const name of LISTS) {
    if (!baseFiles.has(`architecture/${name}`)) {
      console.log(`architecture/${name} does not exist on ${base}; this change introduces it.`);
      continue;
    }
    const before = git('show', `${base}:architecture/${name}`);
    problems.push(...({
      'known-violations.txt': () => newViolations(before, now[name]).map((entry) => `new violation: ${entry}`),
      'known-product-gaps.txt': () => newViolations(before, now[name]).map((entry) => `new product evidence baseline entry: ${entry}`),
      'endpoint-access.txt': () => accessProblems(before, now[name], { adrExists, activeRuleExists }),
      'refusal-cases.txt': () => removedRefusals(before, now[name], new Set(rows(now['endpoint-access.txt']).map(([endpoint]) => endpoint)))
        .map((entry) => `a tested refusal is gone: ${entry}`),
    })[name]());
  }
  for (const violation of checkTelegramLanguageBoundary()) problems.push(violation);
  for (const violation of problems) console.error(violation);
  if (problems.length > 0) process.exit(1);
  console.log(`The guardrail lists protect at least as much as on ${base}.`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main();
