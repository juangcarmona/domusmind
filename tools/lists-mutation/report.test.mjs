import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import test from 'node:test';
import { publishReport, renderReport } from './report.mjs';

const revision = 'a'.repeat(40);
const repository = 'juangcarmona/domusmind';

function fixture(t) {
  const root = mkdtempSync(join(tmpdir(), 'lists-mutation-report-'));
  t.after(() => rmSync(root, { recursive: true }));
  function write(path, contents) {
    const file = join(root, path);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, contents);
  }
  write('docs/product/model/business-rules/br-lists-reorder-full-set.md', '');
  return { root, write };
}

test('survivors link to their source and the rules cited by that source file', (t) => {
  const { root, write } = fixture(t);
  const scope = 'src/backend/DomusMind.Modules.Lists/Domain/Lists';
  write(`${scope}/SharedList.citations.yml`, 'citations:\n  - id: BR-LISTS-REORDER-FULL-SET\n  - id: FR-LISTS-EDIT\n');
  write('dotnet.status', '0 140\n');
  write('web.status', '124 300\n');
  write('web.json', '{"files":');
  write('dotnet.json', JSON.stringify({
    files: {
      [join(root, scope, 'SharedList.cs')]: {
        mutants: [
          { status: 'Killed' }, { status: 'NoCoverage' }, { status: 'CompileError' },
          { status: 'Survived', mutatorName: 'condition', replacement: '<bad>',
            location: { start: { line: 42 } } },
        ],
      },
    },
  }));
  const report = renderReport(root, { root, repository, revision, date: 'today' });
  assert.match(report, new RegExp(`blob/${revision}/${scope}/SharedList.cs#L42`));
  assert.match(report, new RegExp(`blob/${revision}/docs/product/model/business-rules/br-lists-reorder-full-set.md`));
  assert.doesNotMatch(report, /FR-LISTS-EDIT/);
  assert.match(report, /&lt;bad&gt;/);
  assert.doesNotMatch(report, /<bad>/);
  assert.ok(report.indexOf('The Lists API behaviour tests are outside the .NET measurement.') >= 0);
  assert.ok(report.indexOf('The Lists API behaviour tests are outside the .NET measurement.') < report.indexOf('<td>33.33%</td>'));
  assert.match(report, /<td>33\.33%<\/td>/);
  assert.match(report, /<td>Timed out<\/td><td>300<\/td><td>—<\/td>/);
  assert.match(report, /Report data are unavailable/);
});

test('the site uses the latest available report and preserves it when a build has no mutation artifact', (t) => {
  const { root, write } = fixture(t);
  const site = join(root, 'site');
  const artifact = join(root, 'artifact');
  const path = join(site, 'mutation', 'index.html');
  publishReport(site, artifact);
  assert.match(readFileSync(path, 'utf8'), /first nightly Lists mutation report is pending/);
  write('artifact/index.html', 'Measured Lists results');
  publishReport(site, artifact);
  publishReport(site, join(root, 'missing'));
  assert.equal(readFileSync(path, 'utf8'), 'Measured Lists results');
});
