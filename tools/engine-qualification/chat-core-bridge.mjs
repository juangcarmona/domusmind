// Qualification-only buffered Chat Completions -> SSE adaptation. The real core owns routing and accounting.
import { request } from 'node:http';

export async function forwardToCore(req, res, body, model, key) {
  if (req.url !== '/v1/chat/completions' || req.headers.authorization !== 'Bearer ' + key || body.model !== model) {
    res.writeHead(403); res.end(); return;
  }
  const forwarded = { ...body, stream: false };
  delete forwarded.stream_options;
  const encoded = JSON.stringify(forwarded);
  const answer = await new Promise((resolve, reject) => {
    const call = request({ socketPath: '/model.sock', path: '/chat', method: 'POST',
      headers: { 'content-type': 'application/json', authorization: req.headers.authorization } }, upstream => {
      const chunks = []; let size = 0;
      upstream.on('data', chunk => {
        size += chunk.length;
        if (size > 2_000_000) { upstream.destroy(new Error('Core response exceeds the qualification limit')); return; }
        chunks.push(chunk);
      });
      upstream.once('error', reject);
      upstream.once('end', () => resolve({ status: upstream.statusCode, body: Buffer.concat(chunks).toString() }));
    });
    call.once('error', reject);
    call.setTimeout(65000, () => call.destroy(new Error('Core qualification deadline')));
    res.once('close', () => call.destroy());
    call.end(encoded);
  });
  if (answer.status !== 200) {
    res.writeHead(answer.status, { 'content-type': 'application/json' }); res.end(answer.body); return;
  }
  const completion = JSON.parse(answer.body);
  if (completion.choices?.length !== 1 || !completion.choices[0].message) throw new Error('Unsupported completion shape');
  const choice = completion.choices[0];
  const delta = { ...choice.message };
  if (delta.tool_calls) delta.tool_calls = delta.tool_calls.map((call, index) => ({ index, ...call }));
  const frame = { id: completion.id, object: 'chat.completion.chunk', created: completion.created, model: completion.model };
  res.writeHead(200, { 'content-type': 'text/event-stream' });
  res.write('data: ' + JSON.stringify({ ...frame, choices: [{ index: 0, delta, finish_reason: null }] }) + '\n\n');
  res.write('data: ' + JSON.stringify({ ...frame, choices: [{ index: 0, delta: {}, finish_reason: choice.finish_reason }] }) + '\n\n');
  if (completion.usage) res.write('data: ' + JSON.stringify({ ...frame, choices: [], usage: completion.usage }) + '\n\n');
  res.end('data: [DONE]\n\n');
}
