#!/usr/bin/env node
// A spec is a delivery document: it lives while its issue is open (ADR-0031, #612).
//   openspec/specs/            no permanent spec may be added or grow
//   openspec/changes/archive/  a finished change is deleted, not archived
//   openspec/changes/issue-N-* must be gone in the pull request that closes issue N
// The check sees files. It cannot tell whether a decision was lost: the pull request lists what the folder leaves behind.
// Usage: PR_TEXT="<title and body>" scripts/check-throwaway-specs.mjs [base-ref]   (default: origin/main)
import { execFileSync } from 'node:child_process';
import { existsSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const SPECS = 'openspec/specs/';
const CHANGES = 'openspec/changes/';
const ARCHIVE = `${CHANGES}archive/`;

/** The issues that GitHub closes when a pull request with this text merges. */
export function closedIssues(text) {
  const visible = text.replace(/<!--[\s\S]*?-->/g, '').replace(/```[\s\S]*?```/g, '').replace(/`[^`\n]*`/g, '');
  const reference = /\b(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\b:?\s+(?:(?:juangcarmona\/domusmind)?#|https:\/\/github\.com\/juangcarmona\/domusmind\/issues\/)(\d+)\b/gi;
  return [...new Set([...visible.matchAll(reference)].map((match) => Number(match[1])))];
}

/** Lines added to and removed from each file, from `git diff --numstat -z --no-renames`. */
export function changedLines(numstat) {
  return numstat.split('\0').map((line) => /^(\d+|-)\t(\d+|-)\t([\s\S]+)$/.exec(line)).filter(Boolean)
    .map(([, added, removed, path]) => ({ path, net: (Number(added) || 0) - (Number(removed) || 0) }));
}

export function problems({ numstat, added, folders, text }) {
  const grown = changedLines(numstat).filter(({ path, net }) => path.startsWith(SPECS) && net > 0).map(({ path }) => path);
  const closed = closedIssues(text);
  return [
    ...[...new Set([...added.filter((path) => path.startsWith(SPECS)), ...grown])]
      .map((path) => `${path} adds to the permanent specs. What the product does goes to the product model, through a Product Change.`),
    ...added.filter((path) => path.startsWith(ARCHIVE)).map((path) => `${path} archives a change. Delete the folder of a finished change instead.`),
    ...folders.filter((folder) => closed.includes(Number(/^issue-(\d+)(?:-|$)/.exec(folder)?.[1])))
      .map((folder) => `${CHANGES}${folder} is still here and this pull request closes its issue. Move what is worth keeping and delete it.`),
  ];
}

function main() {
  const base = process.argv[2] ?? 'origin/main';
  const git = (...args) => execFileSync('git', args, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const range = `${base}...HEAD`;
  const found = problems({
    numstat: git('diff', '--numstat', '-z', '--no-renames', range, '--', 'openspec'),
    added: git('diff', '--name-only', '-z', '--no-renames', '--diff-filter=A', range, '--', 'openspec').split('\0').filter(Boolean),
    folders: existsSync(CHANGES) ? readdirSync(CHANGES) : [],
    text: process.env.PR_TEXT ?? '',
  });
  for (const problem of found) console.error(problem);
  if (found.length > 0) process.exit(1);
  console.log('No permanent spec was added and no finished change was left behind.');
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main();
