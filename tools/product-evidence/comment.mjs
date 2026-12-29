#!/usr/bin/env node
// Keeps one comment on a pull request: the comparison of the product, and the recorded test results when they are ready.
//   comment.mjs comparison <pr> <comparison.md> <explorer-url>       creates or replaces the comment
//   comment.mjs results <pr> <coverage.json> <explorer-url>          fills in the results of the same commit
// Needs GH_TOKEN, REPO and HEAD_SHA.
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const MARK = '<!-- product-evidence -->';
const START = '<!-- product-evidence:results -->';
const END = '<!-- /product-evidence:results -->';
const LIMIT = 65_000; // GitHub rejects a longer comment.

const headMark = (sha) => `<!-- product-evidence:head=${sha} -->`;
const section = (text) => `${START}\n${text}\n${END}`;

export function comparisonBody(markdown, explorerUrl, sha) {
  const tail = [
    '', section('### Recorded test results\n\nWaiting for the browser journeys.'), '',
    `[Product Explorer of this pull request, with its citations](${explorerUrl}). Download it and open it in a browser.`,
    '', `Commit ${sha.slice(0, 12)}.`,
  ].join('\n');
  const room = LIMIT - tail.length - 400;
  const cut = markdown.length <= room ? markdown
    : `${markdown.slice(0, markdown.lastIndexOf('\n', room))}\n\nThe comparison is too long for a comment. The run summary has all of it.\n`;
  return [MARK, headMark(sha), cut + tail].join('\n');
}

export function resultsText(report, explorerUrl) {
  const groups = Object.entries(report.summary).filter(([, group]) => group.entries > 0);
  const lines = ['### Recorded test results', '', '| Artifacts | Scenarios | Passing | Failing | Stale | No evidence |', '| --- | ---: | ---: | ---: | ---: | ---: |'];
  for (const [status, { entries, states }] of groups) {
    lines.push(`| ${status} | ${entries} | ${states.passing} | ${states.failing} | ${states.outdated} | ${states['no-evidence']} |`);
  }
  const examples = report.entries.filter(({ form, state }) => form === 'structured-behaviour' && state !== 'no-evidence');
  if (examples.length > 0) {
    lines.push('', '<details><summary>Examples with a result</summary>', '');
    for (const { artifact, title, state } of examples) lines.push(`- \`${artifact}\` ${title.replaceAll('<', '&lt;').replaceAll('@', '@\u200b')}: **${state === 'outdated' ? 'stale' : state}**`);
    lines.push('', '</details>');
  }
  lines.push('', 'Only the browser journeys are recorded. "No evidence" means that no recorded result cites the scenario, not that it is untested.',
    '', `[Product Explorer with citations and test results](${explorerUrl}).`);
  return lines.join('\n');
}

/** Null when the comment is about another commit, so an old run never overwrites a newer one. */
export function withResults(body, text, sha) {
  if (!body.includes(headMark(sha))) return null;
  const start = body.indexOf(START);
  const end = body.indexOf(END);
  if (start < 0 || end < start) return null;
  return body.slice(0, start) + section(text) + body.slice(end + END.length);
}

function gh(args, input) {
  const result = spawnSync('gh', ['api', ...args], { encoding: 'utf8', input, maxBuffer: 64 * 1024 * 1024 });
  if (result.error) throw result.error;
  if (result.status !== 0) throw new Error(result.stderr);
  return result.stdout;
}

function main([mode, pr, file, explorerUrl]) {
  const { REPO, HEAD_SHA } = process.env;
  if (!/^\d+$/.test(pr) || !REPO || !HEAD_SHA) throw new Error('A pull request number, REPO and HEAD_SHA are required.');
  const found = gh([`repos/${REPO}/issues/${pr}/comments`, '--paginate', '--jq',
    `.[] | select(.user.login == "github-actions[bot]" and (.body | startswith("${MARK}"))) | {id, body} | @json`]);
  const existing = found.split('\n').filter(Boolean).map((line) => JSON.parse(line))[0];
  const body = mode === 'comparison'
    ? comparisonBody(readFileSync(file, 'utf8'), explorerUrl, HEAD_SHA)
    : existing && withResults(existing.body, resultsText(JSON.parse(readFileSync(file, 'utf8')), explorerUrl), HEAD_SHA);
  if (!body) return void console.log('There is no comment for this commit, so there is nothing to fill in.');
  const path = existing ? [`repos/${REPO}/issues/comments/${existing.id}`, '-X', 'PATCH'] : [`repos/${REPO}/issues/${pr}/comments`, '-X', 'POST'];
  gh([...path, '--input', '-'], JSON.stringify({ body }));
  console.log(`${existing ? 'Updated' : 'Created'} the product comment.`);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
