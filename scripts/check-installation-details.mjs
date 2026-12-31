#!/usr/bin/env node
// DomusMind is a product that anyone can install. The details of one installation stay out of this public repository:
//   private addresses   192.168.x.x and 10.x.x.x. Use 192.0.2.x (RFC 5737), or 10.0.0.x where the code needs a private one
//   private words       names of machines, places, bots, personal folders and private repositories
// The words are not listed here, because the list would publish them. They come from INSTALLATION_WORDS (one regular
// expression per line) or from the file that INSTALLATION_WORDS_FILE names. Without them, the other checks still run.
// A finding never prints the word: the log of a public repository is public too.
// Usage: PR_TEXT="<title and body>" scripts/check-installation-details.mjs [base-ref]   (the base adds commit messages)
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const GENERATED = /(^|\/)(package-lock\.json|pnpm-lock\.yaml)$|\.lock\.yml$/;
const RULES = [
  ['a private address', /(?<![\d.])(?:192\.168\.\d{1,3}|10\.(?!0\.0\.)\d{1,3}\.\d{1,3})\.\d{1,3}(?![\d.]*\d)/],
];

export function privateRules(text) {
  return text.split('\n').map((line) => line.trim()).filter((line) => line && !line.startsWith('#'))
    .map((word) => ['a private word of the installation', new RegExp(word, 'i')]);
}

/** The findings in one text, as "<where>:<line> has <what>". */
export function findings(where, text, extra = []) {
  return text.split('\n').flatMap((line, index) =>
    [...RULES, ...extra].filter(([, pattern]) => pattern.test(line)).map(([what]) => `${where}:${index + 1} has ${what}`));
}

function main() {
  const git = (...args) => execFileSync('git', args, { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
  const file = process.env.INSTALLATION_WORDS_FILE;
  const words = privateRules(process.env.INSTALLATION_WORDS || (file ? readFileSync(file, 'utf8') : ''));
  const found = git('ls-files', '-z').split('\0').filter((path) => path && !GENERATED.test(path)).flatMap((path) => {
    let bytes;
    try { bytes = readFileSync(path); } catch { return []; }
    return [...findings('the path', path, words).map((text) => `${text} (a file under ${path.split('/')[0]})`),
      ...(bytes.includes(0) ? [] : findings(path, bytes.toString('utf8'), words))];
  });
  found.push(...findings('the description of the pull request', process.env.PR_TEXT ?? '', words));
  if (process.argv[2]) found.push(...findings('the commit messages', git('log', '--format=%B', `${process.argv[2]}..HEAD`), words));
  for (const finding of new Set(found)) console.error(finding);
  if (found.length > 0) process.exit(1);
  console.log(`No detail of an installation was found${words.length ? '' : ' (no private words were given)'}.`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main();
