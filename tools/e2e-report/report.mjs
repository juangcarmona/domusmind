import { cp, mkdir, readFile, readdir, rm, stat, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import { stripVTControlCharacters } from 'node:util';

function escapeHtml(value) {
  return String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&#39;');
}

// `depth` is how many folders separate the page from the site root, which holds site.css.
function page(title, depth, body) {
  const home = '../'.repeat(depth);
  return `<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>${title}</title><link rel="stylesheet" href="${home}site.css"><style>body{font-family:system-ui,sans-serif}main{padding:2rem 0 4rem}h1{font-size:clamp(2rem,5vw,3rem)}.scroll{overflow-x:auto}table{border-collapse:collapse;width:100%}th,td{text-align:left;vertical-align:top;padding:.6rem .8rem .6rem 0;border-bottom:1px solid #ddd4e7}td.nowrap{white-space:nowrap}code,pre{overflow-wrap:anywhere}pre{white-space:pre-wrap}.failed,[role=alert]{color:#a1223b}.shots{display:flex;flex-wrap:wrap;align-items:flex-start;gap:1rem}figure{margin:0;width:min(100%,260px)}img{max-width:100%;border:1px solid #ddd4e7}.unit{display:none}@media(max-width:640px){.unit{display:inline}.runs thead{display:none}.runs tr{display:flex;flex-wrap:wrap;column-gap:.75rem;padding:.6rem 0;border-bottom:1px solid #ddd4e7}.runs td{border:0;padding:0}.runs td.subject{order:1;width:100%}}</style><main><p><a href="${home}">DomusMind Engineering</a></p>${body}</main></html>\n`;
}

function formatDuration(milliseconds) {
  if (!Number.isFinite(milliseconds)) return '—';
  const seconds = Math.round(milliseconds / 1000);
  return seconds < 60 ? `${seconds} s` : `${Math.floor(seconds / 60)} min ${seconds % 60} s`;
}

const IMAGE_EXTENSIONS = { 'image/png': 'png', 'image/jpeg': 'jpg' };

// Writes each image attachment next to the run page and returns what the page shows.
async function writeScreenshots(tests, output) {
  const shots = [];
  for (const test of tests) {
    for (const attachment of test.attachments) {
      const extension = IMAGE_EXTENSIONS[attachment.contentType];
      if (!extension) continue;
      const bytes = attachment.body ? Buffer.from(attachment.body, 'base64')
        : attachment.path ? await readFile(attachment.path).catch(() => null) : null;
      if (!bytes) continue;
      const name = attachment.name.replace(/\.(png|jpe?g)$/i, '').replace(/[^A-Za-z0-9._-]+/g, '-');
      const file = `screenshots/${shots.length + 1}-${name}.${extension}`;
      await mkdir(join(output, 'screenshots'), { recursive: true });
      await writeFile(join(output, file), bytes);
      shots.push({ file, name, journey: test.title });
    }
  }
  return shots;
}

export function collectTests(suites = []) {
  const rows = [];
  function visit(items, parents = []) {
    for (const suite of items) {
      const titles = suite.title ? [...parents, suite.title] : parents;
      visit(suite.suites ?? [], titles);
      const specs = suite.specs ?? (suite.tests ? [{ title: '', tests: suite.tests }] : []);
      for (const spec of specs) {
        for (const test of spec.tests ?? []) {
          const result = (test.results ?? []).at(-1);
          const status = !result ? 'missing'
            : test.status === 'flaky' ? 'inconclusive'
            : test.status === 'unexpected' || ['failed', 'timedOut', 'interrupted'].includes(result.status) ? 'failed'
            : result.status === 'skipped' ? 'skipped'
            : result.status === 'passed' ? 'passed' : 'inconclusive';
          rows.push({
            title: [...titles, spec.title, test.title].filter(Boolean).join(' › '),
            status,
            duration: result?.duration ?? 0,
            attachments: (result?.attachments ?? []).map(({ name, contentType, path, body }) => ({ name, contentType, path, ...(body && { body }) })),
            ...(result?.errors?.length && { errors: result.errors.map((error) => stripVTControlCharacters(error.message ?? '')) }),
          });
        }
      }
    }
  }
  visit(suites);
  return rows;
}

export async function prepareReport({ resultsPath, htmlReportDirectory, outputDirectory, metadata }) {
  const output = resolve(outputDirectory);
  await rm(output, { recursive: true, force: true });
  await mkdir(output, { recursive: true });

  let tests = [];
  let sourceReportError = null;
  try {
    const results = JSON.parse(await readFile(resultsPath, 'utf8'));
    tests = collectTests(results.suites);
  } catch (error) {
    sourceReportError = error.message;
  }

  let outcome = tests.some((test) => test.status === 'failed') ? 'failed'
    : tests.length === 0 || tests.some((test) => test.status === 'missing') ? 'missing-evidence'
    : tests.every((test) => test.status === 'passed') ? 'passed' : 'inconclusive';

  if (tests.length > 0) {
    try {
      await readFile(join(htmlReportDirectory, 'index.html'));
      await cp(htmlReportDirectory, join(output, 'playwright'), { recursive: true });
    } catch {
      sourceReportError = 'Playwright HTML report was not produced.';
      if (outcome !== 'failed') outcome = 'missing-evidence';
    }
  }
  const durationMs = tests.reduce((total, test) => total + test.duration, 0);
  const records = tests.map((test) => ({ ...test, attachments: test.attachments.map(({ body, ...attachment }) => attachment) }));
  await writeFile(join(output, 'latest.json'), `${JSON.stringify({ ...metadata, outcome, journeyCount: tests.length, durationMs }, null, 2)}\n`);
  await writeFile(join(output, 'results.json'), `${JSON.stringify({ metadata, outcome, sourceReportError, tests: records }, null, 2)}\n`);
  const shots = await writeScreenshots(tests, output);

  const rows = tests.map((test) => `<tr><td>${escapeHtml(test.title)}</td><td class="${escapeHtml(test.status)}">${escapeHtml(test.status)}</td><td class="nowrap">${formatDuration(test.duration)}</td></tr>`).join('\n');
  const errors = tests.filter((test) => test.errors).map((test) => `<h3>${escapeHtml(test.title)}</h3>${test.errors.map((error) => `<pre class="failed">${escapeHtml(error)}</pre>`).join('')}`).join('\n');
  const gallery = shots.map((shot) => `<figure><a href="${shot.file}"><img src="${shot.file}" alt="${escapeHtml(shot.name)}" loading="lazy"></a><figcaption><strong>${escapeHtml(shot.name)}</strong><br>${escapeHtml(shot.journey)}</figcaption></figure>`).join('\n');
  const reportLink = tests.length > 0 && sourceReportError === null ? '<p><a href="playwright/index.html">Open the detailed Playwright report</a></p>' : '';
  const warning = outcome === 'missing-evidence' ? `<p role="alert">${tests.length === 0 ? 'No journeys were recorded.' : 'Required report evidence is missing.'} This report does not represent a successful run.</p>` : '';
  const subject = metadata.commitSubject ? `<dt>Change</dt><dd>${escapeHtml(metadata.commitSubject)}</dd>` : '';
  const html = page('DomusMind E2E report', 3, `<p><a href="../../">All browser reports</a></p><h1>DomusMind browser report</h1><p class="${outcome}"><strong>${escapeHtml(outcome.toUpperCase())}</strong> · ${tests.length} journey record(s) · ${formatDuration(durationMs)}</p>${warning}<dl>${subject}<dt>Commit</dt><dd><code>${escapeHtml(metadata.commitSha)}</code></dd><dt>Workflow run</dt><dd><a href="${escapeHtml(metadata.runUrl)}">${escapeHtml(metadata.runId)}</a></dd><dt>Created (UTC)</dt><dd>${escapeHtml(metadata.createdAt)}</dd></dl>${reportLink}${errors && `<h2>Errors</h2>${errors}`}<h2>Journeys</h2><div class="scroll"><table><thead><tr><th>Journey</th><th>Outcome</th><th>Duration</th></tr></thead><tbody>${rows}</tbody></table></div>${gallery && `<h2>Screenshots</h2><div class="shots">${gallery}</div>`}`);
  await writeFile(join(output, 'index.html'), html);
  return { outcome, journeyCount: tests.length, publishable: true };
}

async function directorySize(directory) {
  let bytes = 0;
  for (const entry of await readdir(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) bytes += await directorySize(path);
    else if (entry.isFile()) bytes += (await stat(path)).size;
  }
  return bytes;
}

// GitHub Pages rejects sites above 1 GB; the margin leaves room for the other sections.
const SITE_BUDGET_BYTES = 800_000_000;

// Reports published before a field existed show a dash instead of it.
function indexRow(report) {
  const repository = String(report.runUrl ?? '').match(/^(https:\/\/github\.com\/[^/]+\/[^/]+)\/actions\//)?.[1];
  const sha = escapeHtml(String(report.commitSha ?? '').slice(0, 8));
  const commit = repository ? `<a href="${escapeHtml(`${repository}/commit/${report.commitSha}`)}"><code>${sha}</code></a>` : `<code>${sha}</code>`;
  let subject = escapeHtml(report.commitSubject ?? '—');
  if (repository) subject = subject.replace(/\(#(\d+)\)$/, (_, number) => `(<a href="${escapeHtml(repository)}/pull/${number}">#${number}</a>)`);
  const run = report.runUrl ? `<a href="${escapeHtml(report.runUrl)}">run</a>` : '—';
  const created = escapeHtml(String(report.createdAt).slice(0, 16).replace('T', ' '));
  return `<tr><td><a class="${escapeHtml(report.outcome)}" href="runs/${encodeURIComponent(report.key)}/">${escapeHtml(report.outcome)}</a></td><td class="nowrap">${created}</td><td>${commit}</td><td class="subject">${subject}</td><td class="nowrap">${escapeHtml(report.journeyCount ?? '—')}<span class="unit"> journeys</span></td><td class="nowrap">${formatDuration(report.durationMs)}</td><td>${run}</td></tr>`;
}

const RECENT_REPORTS = 5;
const DAILY_HISTORY_DAYS = 14;
const UNSUCCESSFUL_REPORTS = 5;

// `reports` is sorted newest first. Days are UTC and counted back from the newest report.
function selectRetained(reports) {
  const day = (report) => String(report.createdAt).slice(0, 10);
  const oldestDay = reports.length === 0 ? '' : new Date(Date.parse(day(reports[0])) - (DAILY_HISTORY_DAYS - 1) * 86_400_000).toISOString().slice(0, 10);
  const days = new Set();
  let unsuccessful = 0;
  return reports.filter((report, index) => {
    const lastOfDay = !days.has(day(report)) && day(report) >= oldestDay;
    days.add(day(report));
    const recentFailure = report.outcome !== 'passed' && unsuccessful++ < UNSUCCESSFUL_REPORTS;
    return index < RECENT_REPORTS || lastOfDay || recentFailure;
  });
}

export async function addReportToSite(siteDirectory, reportDirectory, { runKey, maxBytes = SITE_BUDGET_BYTES }) {
  const root = resolve(siteDirectory);
  const runs = join(root, 'e2e', 'runs');
  const current = join(runs, runKey);
  await mkdir(runs, { recursive: true });
  await cp(reportDirectory, current, { recursive: true, force: true });

  const runEntries = await readdir(runs, { withFileTypes: true });
  const reports = [];
  for (const entry of runEntries) {
    if (!entry.isDirectory()) continue;
    try {
      const metadata = JSON.parse(await readFile(join(runs, entry.name, 'latest.json'), 'utf8'));
      reports.push({ key: entry.name, ...metadata });
    } catch { /* Unrecognized old directories are left untouched and excluded from the index. */ }
  }
  reports.sort((a, b) => b.createdAt.localeCompare(a.createdAt));
  const retained = selectRetained(reports);
  // Earlier publications copied raw evidence that the Playwright report already holds.
  for (const report of reports) await rm(join(runs, report.key, 'evidence'), { recursive: true, force: true });
  let siteBytes = await directorySize(root);
  for (const report of reports) if (!retained.includes(report)) siteBytes -= await directorySize(join(runs, report.key));
  // Over budget, the oldest passing report goes first; the newest report always stays.
  while (siteBytes > maxBytes && retained.length > 1) {
    let index = retained.findLastIndex((report, position) => position > 0 && report.outcome === 'passed');
    if (index < 0) index = retained.length - 1;
    const [dropped] = retained.splice(index, 1);
    siteBytes -= await directorySize(join(runs, dropped.key));
  }
  if (siteBytes > maxBytes) throw new Error(`The site is ${siteBytes} bytes with one report, above the ${maxBytes} byte budget.`);
  const keep = new Set(retained.map((report) => report.key));
  for (const report of reports) if (!keep.has(report.key)) await rm(join(runs, report.key), { recursive: true, force: true });

  const e2eDirectory = join(root, 'e2e');
  await mkdir(e2eDirectory, { recursive: true });
  const rows = retained.map(indexRow).join('\n');
  await writeFile(join(e2eDirectory, 'index.html'), page('DomusMind E2E reports', 1, `<h1>Browser journey reports</h1><p>Latest report: <a href="latest/">open latest</a>. ${retained.length} reports kept: the ${RECENT_REPORTS} newest, the last of each day for ${DAILY_HISTORY_DAYS} days and the ${UNSUCCESSFUL_REPORTS} newest that did not pass.</p><div class="scroll"><table class="runs"><thead><tr><th>Outcome</th><th>Created (UTC)</th><th>Commit</th><th>Change</th><th>Journeys</th><th>Duration</th><th>Workflow</th></tr></thead><tbody>${rows}</tbody></table></div>`));
  await writeFile(join(e2eDirectory, 'latest.json'), `${JSON.stringify(retained[0] ?? {}, null, 2)}\n`);
  await rm(join(e2eDirectory, 'latest'), { recursive: true, force: true });
  await mkdir(join(e2eDirectory, 'latest'), { recursive: true });
  await writeFile(join(e2eDirectory, 'latest', 'index.html'), `<!doctype html><meta http-equiv="refresh" content="0;url=../runs/${encodeURIComponent(retained[0]?.key ?? '')}/"><a href="../runs/${encodeURIComponent(retained[0]?.key ?? '')}/">Open latest report</a>\n`);
  return { reports: retained.length, latest: retained[0]?.key };
}

if (process.argv[1] && resolve(process.argv[1]) === new URL(import.meta.url).pathname) {
  const [command, ...args] = process.argv.slice(2);
  if (command === 'prepare' && args.length === 4) {
    const [resultsPath, htmlDirectory, outputDirectory, metadataPath] = args;
    const metadata = JSON.parse(await readFile(metadataPath, 'utf8'));
    const result = await prepareReport({ resultsPath, htmlReportDirectory: htmlDirectory, outputDirectory, metadata });
    process.stdout.write(`${JSON.stringify(result)}\n`);
    if (result.outcome !== 'passed') process.exitCode = 1;
  } else if (command === 'publish' && args.length === 3) {
    const [siteDirectory, reportDirectory, runKey] = args;
    const result = await addReportToSite(siteDirectory, reportDirectory, { runKey });
    process.stdout.write(`${JSON.stringify(result)}\n`);
  } else {
    process.stderr.write('Usage: report.mjs prepare <results.json> <html-dir> <output-dir> <metadata.json> | publish <site-dir> <report-dir> <run-key>\n');
    process.exitCode = 2;
  }
}
