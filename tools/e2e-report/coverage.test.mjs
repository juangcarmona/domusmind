import assert from 'node:assert/strict';
import { readFile, readdir } from 'node:fs/promises';
import test from 'node:test';

const root = new URL('../../', import.meta.url);

test('every browser spec is run by a workflow', async () => {
  const specs = (await readdir(new URL('src/web/app/e2e/', root))).filter((name) => name.endsWith('.e2e.ts'));
  const workflows = (await readdir(new URL('.github/workflows/', root))).filter((name) => name.endsWith('.yml'));
  const commands = [];
  for (const workflow of workflows) {
    const text = await readFile(new URL(`.github/workflows/${workflow}`, root), 'utf8');
    commands.push(...text.split('\n').filter((line) => line.trim().startsWith('run: npm run test:e2e ')));
  }
  const selected = new Set(commands.flatMap((command) => command.trim().split(/\s+/)));

  assert.ok(specs.length > 0, 'no browser specs found');
  assert.deepEqual(specs.filter((spec) => !selected.has(`e2e/${spec}`)), []);
});
