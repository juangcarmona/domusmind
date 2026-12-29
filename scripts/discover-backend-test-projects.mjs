import { readdir } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

async function findProjects(root, relative = '') {
  const directory = path.join(root, relative);
  const entries = await readdir(directory, { withFileTypes: true });
  const projects = [];
  for (const entry of entries.sort((a, b) => a.name.localeCompare(b.name))) {
    const child = path.posix.join(relative, entry.name);
    if (entry.isFile() && entry.name.endsWith('.csproj')) {
      const project = child.slice(0, -'.csproj'.length);
      projects.push({ path: project, name: path.posix.basename(project) });
    } else if (entry.isDirectory() && entry.name !== 'bin' && entry.name !== 'obj') {
      projects.push(...await findProjects(root, child));
    }
  }
  return projects;
}

export async function discoverBackendTestProjects(root) {
  const projects = await findProjects(root);
  if (projects.length === 0) throw new Error(`No backend test project was found under ${root}.`);
  return projects;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const root = path.resolve(process.argv[2] ?? 'tests/backend');
    process.stdout.write(`${JSON.stringify(await discoverBackendTestProjects(root))}\n`);
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
