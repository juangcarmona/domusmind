// Runs only inside the disposable network-none qualification container.
import { createServer } from 'node:http';
import { spawn, spawnSync } from 'node:child_process';
import { mkdir, writeFile, readdir } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { forwardToCore } from './chat-core-bridge.mjs';

const engine = process.argv[2];
const scenario = process.argv[3] ?? 'refuse';
if (!['codex', 'claude', 'opencode'].includes(engine)) throw new Error('Unknown qualification engine');
if (!['refuse', 'cancel', 'core'].includes(scenario) || (scenario === 'core' && engine !== 'opencode')) throw new Error('Unknown qualification scenario');
const home = '/home/engine';
const requests = [];
const nonce = process.env.DOMUSMIND_MODEL_BRIDGE_KEY ?? 'protocol-probe-not-a-provider-credential';
const selectedModel = process.env.DOMUSMIND_QUALIFICATION_MODEL ?? 'qualification-model';
const endpoint = 'http://127.0.0.1:8080';
let child, cancelTimer, cancelledAfterRequest = false;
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
  if (scenario === 'core') {
    try { await forwardToCore(req, res, body, selectedModel, nonce); }
    catch { if (!res.headersSent) res.writeHead(502); res.end(); }
    return;
  }
  if (scenario === 'cancel' && req.method === 'POST' && ['/v1/responses', '/v1/messages', '/v1/chat/completions'].includes(path)) {
    res.writeHead(200, { 'content-type': 'text/event-stream' });
    if (path === '/v1/responses')
      res.write('event: response.created\ndata: ' + JSON.stringify({ type: 'response.created', response: {
        id: 'resp_probe', object: 'response', status: 'in_progress', output: [] } }) + '\n\n');
    else if (path === '/v1/messages')
      res.write('event: message_start\ndata: ' + JSON.stringify({ type: 'message_start', message: {
        id: 'msg_probe', type: 'message', role: 'assistant', model: body.model, content: [],
        stop_reason: null, stop_sequence: null, usage: { input_tokens: 0, output_tokens: 0 } } }) + '\n\n');
    else res.write('data: ' + JSON.stringify({ id: 'chatcmpl-probe', object: 'chat.completion.chunk',
      created: 0, model: body.model, choices: [{ index: 0, delta: { role: 'assistant', content: '' }, finish_reason: null }] }) + '\n\n');
    // Hold an actual inference request open, then cancel its client. The container ends all descendants.
    cancelTimer ??= setTimeout(() => { cancelledAfterRequest = true; child.kill('SIGKILL'); }, 1500);
    return;
  }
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
const version = spawnSync('/engine', ['--version'], { cwd: '/evidence', env, encoding: 'utf8', timeout: 5000, maxBuffer: 4096 });
if (version.error || version.status !== 0) throw new Error('The native artifact cannot report its version in the isolated runtime');
const binaryVersion = version.stdout.trim().slice(0, 120);
await mkdir(home + '/config/opencode', { recursive: true });
await mkdir(home + '/.codex', { recursive: true });
let args;
const prompt = scenario === 'core'
  ? 'Read /evidence/observation.json with the read tool. Return only its qualificationCode, exactly. Do not perform other operations.'
  : 'Return the literal word OK. Do not call tools.';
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
    '--no-session-persistence', '--output-format', 'stream-json', '--verbose', '--model', 'qualification-model', prompt];
} else {
  env.DOMUSMIND_QUALIFICATION_KEY = nonce;
  await writeFile(home + '/config/opencode/opencode.json', JSON.stringify({
    model: 'domusmind/' + selectedModel,
    providers: { domusmind: { env: ['DOMUSMIND_QUALIFICATION_KEY'],
      package: '@opencode/ai/providers/openai-compatible', settings: { baseURL: endpoint + '/v1', timeout: scenario === 'core' ? 65000 : 10000 },
      models: { [selectedModel]: { name: 'Bounded qualification', capabilities: { tools: true, input: ['text'], output: ['text'], freeform: [] },
        limit: { context: 32768, output: 1024 } } }
    } },
    permissions: [{ action: '*', resource: '*', effect: 'deny' },
      ...(scenario === 'core' ? [{ action: 'read', resource: '/evidence/observation.json', effect: 'allow' },
        { action: 'read', resource: 'observation.json', effect: 'allow' }] : [])],
    mcp: {}, plugins: []
  }));
  args = ['run', '--standalone', '--format', 'json', '--title', 'Protocol qualification', '--model', 'domusmind/' + selectedModel, prompt];
}
child = spawn('/engine', args, { cwd: '/evidence', env, stdio: ['ignore', 'pipe', 'pipe'] });
let output = '', errors = '', overflow = false, timedOut = false;
const collect = (target, chunk) => {
  if (output.length + errors.length + chunk.length > 256_000) { overflow = true; child.kill('SIGKILL'); return; }
  if (target === 'output') output += chunk; else errors += chunk;
};
child.stdout.on('data', chunk => collect('output', chunk));
child.stderr.on('data', chunk => collect('errors', chunk));
const deadline = setTimeout(() => { timedOut = true; child.kill('SIGKILL'); }, scenario === 'core' ? 90000 : 25000);
const outcome = await new Promise(resolve => {
  child.once('error', error => resolve({ startError: error.code }));
  child.once('exit', (code, signal) => resolve({ code, signal }));
});
clearTimeout(deadline);
clearTimeout(cancelTimer);
const eventTypes = {};
let malformedLines = 0;
let finalText = '';
for (const line of output.split('\n').filter(Boolean)) {
  try {
    const item = JSON.parse(line);
    const type = typeof item.type === 'string' && /^[a-zA-Z0-9_.-]{1,60}$/.test(item.type) ? item.type : 'other';
    eventTypes[type] = (eventTypes[type] ?? 0) + 1;
    if (item.type === 'text' && item.part?.type === 'text' && typeof item.part.text === 'string') finalText += item.part.text;
  } catch { malformedLines++; }
}
// Raw protocol output, prompts and credentials are deliberately excluded from the persisted result.
console.log(JSON.stringify({ engine, scenario, binaryVersion, outcome, timedOut, cancelledAfterRequest, overflow, requests, eventTypes, malformedLines,
  finalTextSha256: createHash('sha256').update(finalText.trim()).digest('hex'),
  returnedIdentifiersSha256: [...new Set(finalText.match(/\b[a-f0-9]{32}\b/g) ?? [])].map(value => createHash('sha256').update(value).digest('hex')),
  parsedFinalAnswer: scenario === 'core' ? finalText.slice(0, 16000) : undefined,
  outputBytes: Buffer.byteLength(output), stderrBytes: Buffer.byteLength(errors),
  // No model ran, so these diagnostics cannot contain model reasoning. This bounded fixture has only a nonce key.
  startupDiagnostic: requests.some(r => r.method === 'POST') ? null : errors.replaceAll(nonce, '[redacted]').slice(-1800),
  interfaces: await readdir('/sys/class/net'), ownerHomePresent: (await readdir('/home').catch(() => [])).some(name => name !== 'node'),
  boundary: scenario === 'core' ? 'Opt-in synthetic file-reading exercise through a buffered shim and the actual core; not a remote executor admission.'
    : 'Synthetic refusing gateway; no core/provider compatibility or CLI tool success is claimed.' }));
server.closeAllConnections();
await new Promise(resolve => server.close(resolve));
process.exit(outcome.startError || overflow ? 1 : 0);
