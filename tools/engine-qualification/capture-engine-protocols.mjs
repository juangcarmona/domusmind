// Explicit opt-in local qualification. No owner configuration or provider credentials are imported.
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { createHash, randomUUID } from 'node:crypto';
import { createReadStream } from 'node:fs';
import { mkdtemp, copyFile, chmod, readFile, open, rm, stat } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, isAbsolute, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const exec = promisify(execFile);
const [manifestPath, evidencePath, scenario = 'refuse'] = process.argv.slice(2);
if (!manifestPath || !evidencePath) throw new Error('Usage: node capture-engine-protocols.mjs <manifest.json> <new-private-evidence.json>');
if (!['refuse', 'cancel'].includes(scenario)) throw new Error('Scenario must be refuse or cancel');
const manifest = JSON.parse(await readFile(manifestPath, 'utf8'));
if (!/^sha256:[a-f0-9]{64}$/.test(manifest.image)) throw new Error('Pin the local runtime image by content ID');
const script = join(dirname(fileURLToPath(import.meta.url)), 'protocol-capture.mjs');
const results = [];
async function digest(path) {
  const hash = createHash('sha256');
  for await (const chunk of createReadStream(path)) hash.update(chunk);
  return hash.digest('hex');
}
for (const engine of ['codex', 'claude', 'opencode']) {
  const artifact = manifest.engines?.[engine];
  if (!artifact || !isAbsolute(artifact.path) || !/^[a-f0-9]{64}$/.test(artifact.sha256) || typeof artifact.version !== 'string')
    throw new Error('Each engine needs an absolute binary path, exact version and SHA-256');
  if (!(await stat(artifact.path)).isFile()) throw new Error('The engine artifact is not a regular file');
  const directory = await mkdtemp(join(tmpdir(), 'domusmind-659-protocol-'));
  const binary = join(directory, 'engine');
  const container = 'domusmind-659-' + engine + '-' + randomUUID();
  let created = false, removed = false;
  try {
    await copyFile(artifact.path, binary);
    await chmod(binary, 0o555);
    if (await digest(binary) !== artifact.sha256) throw new Error('Engine digest differs from the reviewed artifact');
    await exec('docker', ['create', '--name', container, '--label', 'codex.task=domusmind-659-protocol',
      '--network=none', '--read-only', '--user=10000:10000', '--cap-drop=ALL', '--security-opt=no-new-privileges',
      '--pids-limit=128', '--memory=1g', '--memory-swap=1g', '--cpus=1',
      '--tmpfs', '/home/engine:rw,nosuid,nodev,size=67108864,uid=10000,gid=10000,mode=700',
      '--tmpfs', '/tmp:rw,nosuid,nodev,size=134217728,mode=1777',
      '--mount', `type=bind,src=${binary},dst=/engine,readonly`,
      '--mount', `type=bind,src=${script},dst=/capture.mjs,readonly`,
      '--workdir=/evidence', '--entrypoint=/usr/local/bin/node', manifest.image, '/capture.mjs', engine, scenario]);
    created = true;
    const inspect = JSON.parse((await exec('docker', ['inspect', container])).stdout)[0];
    const limits = inspect.HostConfig;
    if (limits.NetworkMode !== 'none' || !limits.ReadonlyRootfs || !limits.CapDrop.includes('ALL')
        || !limits.SecurityOpt.includes('no-new-privileges') || inspect.Config.User !== '10000:10000')
      throw new Error('The actual container does not match the reviewed boundary');
    const { stdout } = await exec('docker', ['start', '--attach', container], { timeout: 45000, maxBuffer: 512000 });
    const result = JSON.parse(stdout.trim());
    const observedVersion = result.binaryVersion?.match(/(?:^|\s)v?(\d+\.\d+\.\d+(?:[-+][A-Za-z0-9.-]+)?)(?:\s|$)/)?.[1];
    if (observedVersion !== artifact.version) throw new Error('The actual native version differs from the reviewed artifact');
    if (result.ownerHomePresent || result.interfaces.some(name => name !== 'lo')) throw new Error('Isolation boundary failed');
    const stopped = JSON.parse((await exec('docker', ['inspect', container])).stdout)[0].State;
    if (stopped.Running || stopped.OOMKilled) throw new Error('The execution did not stop within the qualified limits');
    results.push({ ...result, version: artifact.version, sha256: artifact.sha256, image: manifest.image,
      isolation: { network: limits.NetworkMode, readonlyRoot: limits.ReadonlyRootfs,
        user: inspect.Config.User, capabilitiesDropped: limits.CapDrop, security: limits.SecurityOpt,
        memory: limits.Memory, pids: limits.PidsLimit, nanoCpus: limits.NanoCpus, containerStopped: !stopped.Running } });
    console.log(JSON.stringify({ engine, scenario, requests: result.requests, outcome: result.outcome, cancelledAfterRequest: result.cancelledAfterRequest }));
  } finally {
    if (created) {
      const actual = JSON.parse((await exec('docker', ['inspect', container])).stdout)[0];
      if (actual.Config.Labels['codex.task'] !== 'domusmind-659-protocol') throw new Error('Unexpected container ownership; retaining artifacts');
      await exec('docker', ['rm', '--force', container]);
      removed = true;
    }
    if (!created || removed) await rm(directory, { recursive: true });
  }
}
const file = await open(resolve(evidencePath), 'wx', 0o600);
try { await file.writeFile(JSON.stringify({ at: new Date().toISOString(), results }, null, 2)); }
finally { await file.close(); }
if (results.some(r => !r.requests.some(q => q.method === 'POST' && ['/v1/responses', '/v1/messages', '/v1/chat/completions'].includes(q.path))
  || (scenario === 'cancel' && (!r.cancelledAfterRequest || r.outcome.signal !== 'SIGKILL')))) process.exitCode = 1;
