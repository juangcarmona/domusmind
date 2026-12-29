import assert from 'node:assert/strict';
import { mkdtemp, mkdir, rm, writeFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { discoverBackendTestProjects } from './discover-backend-test-projects.mjs';

async function fixture(run) {
  const root = await mkdtemp(path.join(os.tmpdir(), 'backend-projects-'));
  try { await run(root); } finally { await rm(root, { recursive: true, force: true }); }
}

test('discovers every project recursively and preserves project paths', async () => {
  await fixture(async root => {
    await mkdir(path.join(root, 'TopLevel'), { recursive: true });
    await mkdir(path.join(root, 'Nested', 'Deep'), { recursive: true });
    await writeFile(path.join(root, 'TopLevel', 'DomusMind.Tests.csproj'), '');
    await writeFile(path.join(root, 'Nested', 'Deep', 'DomusMind.Tests.csproj'), '');
    assert.deepEqual(await discoverBackendTestProjects(root), [
      { path: 'Nested/Deep/DomusMind.Tests', name: 'DomusMind.Tests' },
      { path: 'TopLevel/DomusMind.Tests', name: 'DomusMind.Tests' },
    ]);
  });
});

test('fails closed when no test projects are present', async () => {
  await fixture(async root => {
    await assert.rejects(discoverBackendTestProjects(root), /No backend test project was found/);
  });
});

test('discovers the normal repository backend test projects', async () => {
  const projects = await discoverBackendTestProjects(path.resolve('tests/backend'));
  assert.ok(projects.length > 0);
  assert.ok(projects.some(project => project.path === 'DomusMind.Api.Tests/DomusMind.Api.Tests'));
});
