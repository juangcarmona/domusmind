import { chmodSync, copyFileSync, mkdirSync, mkdtempSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { execFileSync, spawnSync } from 'node:child_process';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { afterEach, expect, it } from 'vitest';

const app = resolve(dirname(fileURLToPath(import.meta.url)), '..');
let root;
afterEach(() => { if (root) rmSync(root, { recursive: true, force: true }); });
function repository() {
  root = mkdtempSync(join(tmpdir(), 'web-pre-commit-'));
  const git = (...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8', stdio: 'pipe' });
  git('init', '-q');
  git('config', 'user.name', 'Test Author');
  git('config', 'user.email', 'test@example.invalid');
  for (const dir of ['.githooks', 'src/web/app/scripts', 'src/web/app/src/i18n/locales/en', 'src/web/app/src/i18n/locales/es']) mkdirSync(join(root, dir), { recursive: true });
  copyFileSync(join(app, '../../../.githooks/pre-commit'), join(root, '.githooks/pre-commit'));
  chmodSync(join(root, '.githooks/pre-commit'), 0o755);
  copyFileSync(join(app, 'scripts/check-translations.mjs'), join(root, 'src/web/app/scripts/check-translations.mjs'));
  symlinkSync(join(app, 'node_modules'), join(root, 'src/web/app/node_modules'), 'dir');
  writeFileSync(join(root, 'src/web/app/src/i18n/index.ts'), 'export const SUPPORTED_LANG_CODES = ["en", "es"] as const;');
  const en = join(root, 'src/web/app/src/i18n/locales/en/common.ts');
  const es = join(root, 'src/web/app/src/i18n/locales/es/common.ts');
  writeFileSync(en, 'export default { title: "Title" } as const;');
  writeFileSync(es, 'export default { title: "Título" } as const;');
  git('add', '.githooks', 'src/web/app/scripts', 'src/web/app/src');
  git('commit', '-qm', 'Fixture');
  return { git, es, hook: () => spawnSync('sh', ['.githooks/pre-commit'], { cwd: root, encoding: 'utf8' }) };
}

it('skips translation checks for commits without staged web changes', () => {
  const { git, es, hook } = repository();
  writeFileSync(es, 'export default {} as const;');
  writeFileSync(join(root, 'notes.txt'), 'Documentation');
  git('add', 'notes.txt');
  expect(hook().status).toBe(0);
});

it('rejects a staged missing key even if the working tree already fixes it', () => {
  const { git, es, hook } = repository();
  writeFileSync(es, 'export default {} as const;');
  git('add', 'src/web/app/src/i18n/locales/es/common.ts');
  writeFileSync(es, 'export default { title: "Título" } as const;');
  const result = hook();
  expect(result.status).toBe(1);
  expect(result.stderr).toContain('es/common:title');
});

it('accepts valid staged translations despite an unstaged missing key', () => {
  const { git, es, hook } = repository();
  writeFileSync(es, 'export default { title: "Nombre" } as const;');
  git('add', 'src/web/app/src/i18n/locales/es/common.ts');
  writeFileSync(es, 'export default {} as const;');
  expect(hook().status).toBe(0);
});
