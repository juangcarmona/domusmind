#!/usr/bin/env node
import { cpSync, existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { basename, isAbsolute, join, relative, resolve } from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { parseSidecar } from '../product-evidence/evidence.mjs';
import { safeRelativePath } from '../static-site/static-site.mjs';

const engines = [
  { id: 'dotnet', title: 'Stryker.NET', prefix: 'src/backend/DomusMind.Modules.Lists',
    tests: 'DomusMind.Domain.Tests and DomusMind.Application.Tests, Lists cases' },
  { id: 'web', title: 'StrykerJS', prefix: 'src/web/app',
    tests: 'Lists utils and listsSlice Vitest files' },
];

const html = (text) => String(text).replace(/[&<>"']/g, (char) =>
  ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);

function readOptional(path) {
  return existsSync(path) ? readFileSync(path, 'utf8') : null;
}

function sourcePath(root, prefix, file) {
  const name = file.replaceAll('\\', '/').replace(/^\.\//, '');
  const absolute = isAbsolute(name);
  const path = safeRelativePath(absolute ? relative(root, name).replaceAll('\\', '/') : name);
  if (path.startsWith(prefix + '/')) return path;
  if (absolute) throw new Error(`Mutation source is outside the pilot: ${file}`);
  return `${prefix}/${path}`;
}

function productPaths(root) {
  const model = join(root, 'docs/product/model');
  return new Map(readdirSync(model, { recursive: true })
    .filter((name) => name.endsWith('.md'))
    .map((name) => [basename(name, '.md').toUpperCase(), relative(root, join(model, name)).replaceAll('\\', '/')]));
}

function readCitations(root, file, paths) {
  const sidecar = readOptional(join(root, file.replace(/\.[^.]+$/, '.citations.yml')));
  return [...new Set(sidecar ? parseSidecar(sidecar)
    .map(({ id }) => id).filter((id) => id.startsWith('BR-') || id.startsWith('SB-')) : [])]
    .map((id) => ({ id, path: paths.get(id) }));
}

export function readMeasurement(directory, engine, root = process.cwd(), paths = productPaths(root)) {
  const status = readOptional(join(directory, engine.id + '.status'));
  const [exit, seconds] = status?.trim().split(/\s+/).map(Number) ?? [];
  const report = exit === 0 ? readOptional(join(directory, engine.id + '.json')) : null;
  const count = { Killed: 0, Survived: 0, NoCoverage: 0, Timeout: 0, CompileError: 0, RuntimeError: 0 };
  const survivors = [];
  if (report) {
    for (const [file, { mutants }] of Object.entries(JSON.parse(report).files)) {
      for (const change of mutants) {
        if (Object.hasOwn(count, change.status)) count[change.status]++;
      }
      const survived = mutants.filter(({ status }) => status === 'Survived');
      if (survived.length === 0) continue;
      const path = sourcePath(root, engine.prefix, file);
      const citations = readCitations(root, path, paths);
      for (const { location, mutatorName, replacement } of survived)
        survivors.push({ path, citations, line: Number(location.start.line), mutatorName, replacement });
    }
  }
  const detected = count.Killed + count.Timeout;
  const measured = detected + count.Survived + count.NoCoverage;
  const complete = exit === 0 && Boolean(report);
  const score = complete && measured > 0 ? (100 * detected / measured).toFixed(2) + '%' : '—';
  const outcome = complete ? 'Complete' : [124, 137].includes(exit) ? 'Timed out' : 'Incomplete';
  return { ...engine, outcome, seconds, score, count, survivors, complete };
}

function page(content) {
  return `<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Lists mutation testing | DomusMind Engineering</title><link rel="stylesheet" href="../site.css">
<style>table{border-collapse:collapse;width:100%}td,th{padding:.5rem;border-bottom:1px solid #ccc;text-align:left;overflow-wrap:anywhere}.table{overflow:auto}main{max-width:75rem;margin:auto;padding:1.5rem}</style>
<main><p><a href="../">Engineering reports</a></p><h1>Lists mutation testing</h1>${content}</main></html>\n`;
}

export function renderReport(directory, { repository, revision, runUrl, date, root = process.cwd() }) {
  if (!/^[\w.-]+\/[\w.-]+$/.test(repository) || !/^[a-f\d]{40}$/.test(revision)) {
    throw new Error('Expected a GitHub repository and a full commit SHA');
  }
  const github = `https://github.com/${repository}`;
  if (runUrl && !runUrl.startsWith(`${github}/actions/runs/`)) throw new Error('Invalid workflow URL');
  const source = (path, line = '') => html(`${github}/blob/${revision}/${safeRelativePath(path)}${line ? '#L' + line : ''}`);
  const paths = productPaths(root);
  const reports = engines.map((engine) => readMeasurement(directory, engine, root, paths));
  const run = runUrl ? ` · <a href="${html(runUrl)}">Workflow run</a>` : '';
  const measured = (complete, count) => complete ? count : '—';
  return page(`<p><time>${html(date)}</time> · <a href="${github}/commit/${revision}"><code>${revision.slice(0, 8)}</code></a>${run}</p>
<p>The scores are advisory. Only the tests named below take part. The Lists API behaviour tests are outside the .NET measurement. A survivor can still be caught by those tests.</p>
<p>Elapsed time includes preparation and execution by each mutation engine.</p>
<div class="table"><table><thead><tr><th>Engine and tests</th><th>Result</th><th>Seconds</th><th>Score</th><th>Killed</th><th>Survived</th><th>Uncovered</th><th>Timeouts</th><th>Errors</th></tr></thead><tbody>
${reports.map(({ title, tests, outcome, seconds, score, count, complete }) => `<tr><th scope="row">${html(title)}<br><small>${html(tests)}</small></th><td>${outcome}</td><td>${seconds ?? '—'}</td><td>${score}</td><td>${measured(complete, count.Killed)}</td><td>${measured(complete, count.Survived)}</td><td>${measured(complete, count.NoCoverage)}</td><td>${measured(complete, count.Timeout)}</td><td>${measured(complete, count.CompileError + count.RuntimeError)}</td></tr>`).join('\n')}
</tbody></table></div>
${reports.map(({ title, survivors, complete }) => `<h2>${html(title)} survivors</h2>${!complete ? '<p>Report data are unavailable.</p>' : survivors.length === 0 ? '<p>No survivors recorded.</p>' : `<div class="table"><table><thead><tr><th>Source</th><th>Change</th><th>Cited rules and behaviours</th></tr></thead><tbody>${survivors.map(({ path, line, mutatorName, replacement, citations }) => {
    return `<tr><td><a href="${source(path, line)}">${html(path)}:${line}</a></td><td>${html(mutatorName)}<br><code>${html(replacement)}</code></td><td>${citations.map(({ id, path: artifact }) => artifact ? `<a href="${source(artifact)}">${id}</a>` : id).join('<br>') || 'No rule or behaviour cited'}</td></tr>`;
  }).join('\n')}</tbody></table></div>`}`).join('\n')}`);
}

export function publishReport(site, artifact) {
  const directory = join(site, 'mutation');
  const destination = join(directory, 'index.html');
  mkdirSync(directory, { recursive: true });
  const result = join(artifact, 'index.html');
  if (existsSync(result)) cpSync(result, destination);
  else if (!existsSync(destination)) writeFileSync(destination, page('<p>The first nightly Lists mutation report is pending.</p>'));
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [command, first, second] = process.argv.slice(2);
  if (command === 'render' && first) {
    const repository = process.env.GITHUB_REPOSITORY ?? 'juangcarmona/domusmind';
    const revision = process.env.GITHUB_SHA ?? execFileSync('git', ['rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
    const runUrl = process.env.GITHUB_RUN_ID ? `https://github.com/${repository}/actions/runs/${process.env.GITHUB_RUN_ID}` : null;
    writeFileSync(join(first, 'index.html'), renderReport(first, { repository, revision, runUrl, date: new Date().toISOString() }));
  } else if (command === 'publish' && first && second) {
    publishReport(first, second);
  } else {
    throw new Error('Usage: report.mjs render RESULTS | publish SITE ARTIFACT');
  }
}
