// Runs only inside the disposable network-none qualification container.
import { createServer } from 'node:http';
import { spawn } from 'node:child_process';
import { mkdir, writeFile, readdir } from 'node:fs/promises';
import { existsSync } from 'node:fs';

const engine = process.argv[2];
if (!['codex', 'claude', 'opencode'].includes(engine)) throw new Error('Unknown qualification engine');
const home = '/home/engine';
const requests = [];
const nonce = 'protocol-probe-not-a-provider-credential';
const endpoint = 'http://127.0.0.1:8080';
const server = createServer(async (req, res) => {
  let bytes = 0;
  const chunks = [];
  for await (const chunk of req) {
    bytes += chunk.length;
    if (bytes > 2_000_000) { res.writeHead(413); res.end(); return; }
    chunks.push(chunk);
  }
  let body;
  try { body = JSON.parse(Buffer.concat(chunks).toString()); } catch { body = {}; }
  const path = new URL(req.url, endpoint).pathname;
  requests.push({ method: req.method, path, model: body.model ?? null, stream: body.stream ?? null,
    bodyBytes: bytes, hasCredential: !!(req.headers.authorization || req.headers['x-api-key']) });
  // No upstream exists. Every inference attempt is refused before a model or tool can run.
  const isChat = path === '/v1/chat/completions';
  res.writeHead(isChat ? 400 : 404, { 'content-type': 'application/json' });
  res.end(JSON.stringify({ type: 'error', error: {
    type: 'invalid_request_error', code: isChat ? 'chat.stream_not_supported' : 'protocol_not_supported',
    message: 'Synthetic protocol capture: no model is called.'
  } }));
});
await new Promise(resolve => server.listen(8080, '127.0.0.1', resolve));
const env = { PATH: '/usr/local/bin:/usr/bin:/bin', HOME: home,
  XDG_CONFIG_HOME: home + '/config', XDG_DATA_HOME: home + '/data', XDG_CACHE_HOME: home + '/cache',
  TMPDIR: '/tmp', LANG: 'C.UTF-8', NO_COLOR: '1', CI: '1' };
await mkdir(home + '/config/opencode', { recursive: true });
await mkdir(home + '/.codex', { recursive: true });
let args;
const prompt = 'Return the literal word OK. Do not call tools.';
if (engine === 'codex') {
  await writeFile(home + '/.codex/config.toml', `model = "qualification-model"
model_provider = "domusmind-probe"
[model_providers.domusmind-probe]
name = "Synthetic protocol capture"
base_url = "${endpoint}/v1"
env_key = "DOMUSMIND_QUALIFICATION_KEY"
wire_api = "responses"
request_max_retries = 0
stream_max_retries = 0
`);
  env.DOMUSMIND_QUALIFICATION_KEY = nonce;
  args = ['exec', '--no-subagents', '--ephemeral', '--sandbox', 'read-only', '--skip-git-repo-check', '--json', prompt];
} else if (engine === 'claude') {
  env.ANTHROPIC_BASE_URL = endpoint;
  env.ANTHROPIC_API_KEY = nonce;
  args = ['--bare', '--restricted', '--print', '--tools', '', '--disable-slash-commands',
    '--strict-mcp-config', '--mcp-config', '{"mcpServers":{}}', '--setting-sources', '',
    '--no-session-persistence', '--output-format', 'stream-json', '--verbose', '--model', 'sonnet', prompt];
} else {
  env.DOMUSMIND_QUALIFICATION_KEY = nonce;
  await writeFile(home + '/config/opencode/opencode.json', JSON.stringify({
    model: 'domusmind/qualification-model',
    providers: { domusmind: { env: ['DOMUSMIND_QUALIFICATION_KEY'],
      package: '@opencode/ai/providers/openai-compatible', settings: { baseURL: endpoint + '/v1', timeout: 10000 },
      models: { 'qualification-model': { name: 'Synthetic protocol capture', limit: { context: 32768, output: 256 } } }
    } },
    permissions: [{ action: '*', resource: '*', effect: 'deny' }],
    mcp: {}, plugins: []
  }));
  args = ['run', '--standalone', '--format', 'json', '--model', 'domusmind/qualification-model', prompt];
}
const child = spawn('/engine', args, { cwd: '/evidence', env, stdio: ['ignore', 'pipe', 'pipe'] });
let output = '', errors = '', overflow = false, timedOut = false;
const collect = (target, chunk) => {
  if (output.length + errors.length + chunk.length > 256_000) { overflow = true; child.kill('SIGKILL'); return; }
  if (target === 'output') output += chunk; else errors += chunk;
};
child.stdout.on('data', chunk => collect('output', chunk));
child.stderr.on('data', chunk => collect('errors', chunk));
const deadline = setTimeout(() => { timedOut = true; child.kill('SIGKILL'); }, 25000);
const outcome = await new Promise(resolve => {
  child.once('error', error => resolve({ startError: error.code }));
  child.once('exit', (code, signal) => resolve({ code, signal }));
});
clearTimeout(deadline);
const eventTypes = {};
let malformedLines = 0;
for (const line of output.split('\n').filter(Boolean)) {
  try {
    const item = JSON.parse(line);
    const type = typeof item.type === 'string' && /^[a-zA-Z0-9_.-]{1,60}$/.test(item.type) ? item.type : 'other';
    eventTypes[type] = (eventTypes[type] ?? 0) + 1;
  } catch { malformedLines++; }
}
// Raw protocol output, prompts and credentials are deliberately excluded from the persisted result.
console.log(JSON.stringify({ engine, outcome, timedOut, overflow, requests, eventTypes, malformedLines,
  outputBytes: Buffer.byteLength(output), stderrBytes: Buffer.byteLength(errors),
  // No model ran, so these diagnostics cannot contain model reasoning. This bounded fixture has only a nonce key.
  startupDiagnostic: requests.some(r => r.method === 'POST') ? null : errors.replaceAll(nonce, '[redacted]').slice(-1800),
  interfaces: await readdir('/sys/class/net'), ownerHomePresent: existsSync('/home/juan'),
  boundary: 'Synthetic refusing gateway; no core/provider compatibility or CLI tool success is claimed.' }));
server.closeAllConnections();
await new Promise(resolve => server.close(resolve));
process.exit(outcome.startError || overflow ? 1 : 0);
