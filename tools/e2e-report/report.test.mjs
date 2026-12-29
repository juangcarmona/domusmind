import assert from 'node:assert/strict';
import { mkdtemp, mkdir, readFile, readdir, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { spawnSync } from 'node:child_process';
import { addReportToSite, collectTests, prepareReport } from './report.mjs';

test('collects journeys from nested Playwright suites and preserves result attachments', () => {
  const rows = collectTests([{ title: 'Household', suites: [{ title: 'onboarding', specs: [{ title: 'reaches Agenda', tests: [{ status: 'expected', results: [{ status: 'passed', duration: 42, attachments: [{ name: 'trace', contentType: 'application/zip', path: 'trace.zip' }] }] }] }] }] }]);
  assert.deepEqual(rows, [{ title: 'Household › onboarding › reaches Agenda', status: 'passed', duration: 42, attachments: [{ name: 'trace', contentType: 'application/zip', path: 'trace.zip' }] }]);
});

test('an empty test report produces visible missing evidence, never success', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-report-'));
  try {
    const results = join(directory, 'results.json');
    await writeFile(results, JSON.stringify({ suites: [] }));
    const output = join(directory, 'out');
    const result = await prepareReport({ resultsPath: results, htmlReportDirectory: join(directory, 'absent'), outputDirectory: output, metadata: { commitSha: 'abc123', runId: '42', runUrl: 'https://example.test/42', createdAt: '2026-01-01T00:00:00.000Z' } });
    assert.equal(result.outcome, 'missing-evidence');
    assert.match(await readFile(join(output, 'index.html'), 'utf8'), /No journeys were recorded/);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('required skipped, flaky and absent results never become passing verification', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-outcomes-'));
  try {
    const html = join(directory, 'html');
    await mkdir(html);
    await writeFile(join(html, 'index.html'), '<p>Playwright report</p>');
    const cases = [
      [{ status: 'expected', results: [{ status: 'passed' }] }, 'passed', 'passed'],
      [{ status: 'skipped', results: [{ status: 'skipped' }] }, 'skipped', 'inconclusive'],
      [{ status: 'flaky', results: [{ status: 'failed' }, { status: 'passed' }] }, 'inconclusive', 'inconclusive'],
      [{ status: 'expected', results: [{ status: 'failed' }] }, 'failed', 'failed'],
      [{ status: 'unexpected', results: [{ status: 'timedOut' }] }, 'failed', 'failed'],
      [{ status: 'expected', results: [] }, 'missing', 'missing-evidence'],
    ];
    for (const [record, status, outcome] of cases) {
      const suites = [{ specs: [{ title: 'selected journey', tests: [record] }] }];
      assert.equal(collectTests(suites)[0].status, status);
      const results = join(directory, 'results.json');
      await writeFile(results, JSON.stringify({ suites }));
      const output = join(directory, 'out');
      const result = await prepareReport({ resultsPath: results, htmlReportDirectory: html, outputDirectory: output, metadata: {} });
      assert.equal(result.outcome, outcome);
      assert.equal(JSON.parse(await readFile(join(output, 'results.json'), 'utf8')).outcome, outcome);
      assert.equal(JSON.parse(await readFile(join(output, 'latest.json'), 'utf8')).outcome, outcome);
      const metadata = join(directory, 'metadata.json');
      await writeFile(metadata, '{}');
      const cli = spawnSync(process.execPath, ['tools/e2e-report/report.mjs', 'prepare', results, html, output, metadata]);
      assert.equal(cli.status, outcome === 'passed' ? 0 : 1, cli.stderr.toString());
    }
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('a passing result without its HTML report is visible missing evidence in all outputs', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-html-'));
  try {
    const results = join(directory, 'results.json');
    await writeFile(results, JSON.stringify({ suites: [{ tests: [{ status: 'expected', results: [{ status: 'passed' }] }] }] }));
    const html = join(directory, 'html');
    await mkdir(html); // The workflow creates the directory even when Playwright never writes a report.
    const output = join(directory, 'out');
    const result = await prepareReport({ resultsPath: results, htmlReportDirectory: html, outputDirectory: output, metadata: {} });
    assert.equal(result.outcome, 'missing-evidence');
    const report = JSON.parse(await readFile(join(output, 'results.json'), 'utf8'));
    assert.equal(report.outcome, 'missing-evidence');
    assert.match(report.sourceReportError, /HTML report/);
    assert.equal(JSON.parse(await readFile(join(output, 'latest.json'), 'utf8')).outcome, 'missing-evidence');
    const page = await readFile(join(output, 'index.html'), 'utf8');
    assert.match(page, /Required report evidence is missing/);
    assert.doesNotMatch(page, /href="playwright\/index.html"/);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('a failed browser journey is retained as failed evidence', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-failed-report-'));
  try {
    const results = join(directory, 'results.json');
    await writeFile(results, JSON.stringify({ suites: [{ title: 'household.e2e.ts', specs: [{ title: 'reaches Agenda', tests: [{ status: 'unexpected', results: [{ status: 'failed', duration: 23, attachments: [] }] }] }] }] }));
    const output = join(directory, 'out');
    const result = await prepareReport({ resultsPath: results, htmlReportDirectory: join(directory, 'absent'), outputDirectory: output, metadata: { commitSha: 'abc123', runId: '42', runUrl: 'https://example.test/42', createdAt: '2026-01-01T00:00:00.000Z' } });
    assert.equal(result.outcome, 'failed');
    const report = await readFile(join(output, 'index.html'), 'utf8');
    assert.match(report, /reaches Agenda/);
    assert.match(report, /failed/i);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('keeps the newest reports, one per day and recent failures, with a stable latest report', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-site-'));
  try {
    const site = join(directory, 'site');
    const report = join(directory, 'report');
    await mkdir(report, { recursive: true });
    const runs = [
      ['expired', '2026-01-01T10:00:00Z', 'passed'],
      ['old-failure', '2026-01-02T10:00:00Z', 'failed'],
      ['day-earlier', '2026-01-20T10:00:00Z', 'passed'],
      ['day-last', '2026-01-20T11:00:00Z', 'passed'],
      ...[1, 2, 3, 4, 5, 6].map((index) => [`today-${index}`, `2026-01-21T0${index}:00:00Z`, 'passed']),
    ];
    for (const [runKey, createdAt, outcome] of runs) {
      await writeFile(join(report, 'latest.json'), JSON.stringify({ createdAt, outcome }));
      await writeFile(join(report, 'index.html'), `<p>${runKey}</p>`);
      await addReportToSite(site, report, { runKey });
    }
    assert.deepEqual((await readdir(join(site, 'e2e', 'runs'))).sort(), ['day-last', 'old-failure', 'today-2', 'today-3', 'today-4', 'today-5', 'today-6']);
    assert.match(await readFile(join(site, 'e2e', 'latest', 'index.html'), 'utf8'), /today-6/);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('published reports drop raw evidence and the oldest runs that exceed the size budget', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-budget-'));
  try {
    const site = join(directory, 'site');
    const report = join(directory, 'report');
    await mkdir(join(report, 'evidence'), { recursive: true });
    await writeFile(join(report, 'evidence', 'video.webm'), 'x'.repeat(5000));
    await writeFile(join(report, 'index.html'), 'x'.repeat(1000));
    let result;
    for (let index = 1; index <= 3; index += 1) {
      await writeFile(join(report, 'latest.json'), JSON.stringify({ createdAt: `2026-01-0${index}T00:00:00.000Z` }));
      result = await addReportToSite(site, report, { runKey: `run-${index}`, maxBytes: 3500 });
    }
    assert.equal(result.latest, 'run-3');
    assert.ok(result.reports < 3, 'the budget should have removed a run');
    await assert.rejects(readFile(join(site, 'e2e', 'runs', 'run-3', 'evidence', 'video.webm')));
    await assert.rejects(readFile(join(site, 'e2e', 'runs', 'run-1', 'index.html')));
    assert.doesNotMatch(await readFile(join(site, 'e2e', 'index.html'), 'utf8'), /run-1/);
    await assert.rejects(addReportToSite(site, report, { runKey: 'run-3', maxBytes: 10 }), /byte budget/);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('the run page shows screenshots and errors, and the index reads old and new reports', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-e2e-readable-'));
  try {
    const results = join(directory, 'results.json');
    const image = Buffer.from('not-a-real-png').toString('base64');
    await writeFile(results, JSON.stringify({ suites: [{ specs: [{ title: 'journey', tests: [{ status: 'unexpected', results: [{ status: 'failed', duration: 61_000, errors: [{ message: '\u001b[31mExpected <Agenda>\u001b[39m' }], attachments: [{ name: 'agenda phone.png', contentType: 'image/png', body: image }] }] }] }] }] }));
    const output = join(directory, 'out');
    await prepareReport({ resultsPath: results, htmlReportDirectory: join(directory, 'absent'), outputDirectory: output, metadata: { commitSha: 'abcdef0123456789', commitSubject: 'Fix <Agenda> (#12)', runId: '42', runUrl: 'https://github.com/owner/repo/actions/runs/42', createdAt: '2026-01-02T03:04:05Z' } });
    const run = await readFile(join(output, 'index.html'), 'utf8');
    assert.match(run, /src="screenshots\/1-agenda-phone\.png"/);
    assert.match(run, /Expected &lt;Agenda&gt;/);
    assert.equal(await readFile(join(output, 'screenshots', '1-agenda-phone.png'), 'utf8'), 'not-a-real-png');
    assert.doesNotMatch(await readFile(join(output, 'results.json'), 'utf8'), new RegExp(image));

    const site = join(directory, 'site');
    const old = join(directory, 'old');
    await mkdir(old);
    await writeFile(join(old, 'latest.json'), JSON.stringify({ createdAt: '2026-01-01T00:00:00Z', outcome: 'passed', commitSha: 'oldsha' }));
    await addReportToSite(site, old, { runKey: 'old' });
    await addReportToSite(site, output, { runKey: 'new' });
    const index = await readFile(join(site, 'e2e', 'index.html'), 'utf8');
    assert.match(index, /href="https:\/\/github\.com\/owner\/repo\/commit\/abcdef0123456789"><code>abcdef01<\/code>/);
    assert.match(index, /Fix &lt;Agenda&gt; \(<a href="https:\/\/github\.com\/owner\/repo\/pull\/12">#12<\/a>\)/);
    assert.match(index, /1 min 1 s/);
    assert.match(index, /oldsha/);
  } finally { await rm(directory, { recursive: true, force: true }); }
});
