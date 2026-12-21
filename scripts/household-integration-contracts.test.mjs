import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { isDeepStrictEqual } from 'node:util';
import { test } from 'node:test';

async function readFixture(name) {
  const url = new URL(`../docs/integrations/fixtures/${name}.v1.json`, import.meta.url);
  const fixture = JSON.parse(await readFile(url, 'utf8'));
  assert.equal(fixture.fixtureVersion, 1);
  return fixture;
}

const yaker = await readFixture('yaker-restricted-search');
const herd = await readFixture('herd-private-agenda');

// The fixtures exercise proposed boundaries. These doubles have no real endpoints.
async function searchMenu(transport, authorizedRevisions, resolveCurrentDocument, request = yaker.request) {
  const sourceRevisions = await authorizedRevisions(yaker.member);
  const path = `/v1/domains/${encodeURIComponent(yaker.domain)}/search/restricted`;
  const response = await transport(new Request(new URL(path, 'https://yaker.invalid'), {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ...request, sourceRevisions }),
  }));

  if (!response.ok) {
    if (response.status === 413 || response.status === 422) {
      const code = await response.json().then(body => body?.error?.code, () => undefined);
      if (response.status === 413 && code === 'source_too_large')
        return { status: 'request-too-large', evidence: [] };
      if (response.status === 422 && code === 'invalid_source_scope')
        return { status: 'invalid-scope', evidence: [] };
    }
    return { status: 'unavailable', evidence: [] };
  }

  const evidence = [];
  for (const hit of (await response.json()).results) {
    if (!sourceRevisions.some(pair => pair.sourceKey === hit.sourceKey && pair.revision === hit.revision)) continue;
    const document = await resolveCurrentDocument(yaker.member, hit.sourceKey, hit.revision);
    if (!document?.citationMap) continue;

    const pages = [];
    for (let line = hit.startLine; line <= hit.endLine; line++) {
      const match = document.citationMap.find(range => range.firstLine <= line && line <= range.lastLine);
      if (!match) break;
      pages.push(match.page);
    }
    if (pages.length === 0 || pages.length !== hit.endLine - hit.startLine + 1) continue;

    evidence.push({
      text: hit.text,
      documentId: document.id,
      fileVersion: document.fileVersion,
      pages: [...new Set(pages)],
    });
  }
  return { status: 'ok', evidence };
}

async function runMenuScenario({ status = 200, revoke = false, changeRevision = false,
  hit = yaker.hit, document = yaker.document, request = yaker.request } = {}) {
  const requests = [];
  let allowed = true;
  let revision = document.revision;
  let rechecks = 0;
  const result = await searchMenu(async outgoing => {
    requests.push(new URL(outgoing.url).pathname);
    assert.equal(outgoing.method, 'POST');
    assert.deepEqual(await outgoing.json(), request);
    if (revoke) allowed = false;
    if (changeRevision) revision = 'publication-3';
    return Response.json({ results: [hit] }, { status });
  }, async member => {
    assert.equal(member, yaker.member);
    return request.sourceRevisions;
  }, async (member, sourceKey, expectedRevision) => {
    rechecks++;
    return allowed && member === yaker.member && sourceKey === document.sourceKey &&
      expectedRevision === revision ? document : null;
  }, request);

  assert.deepEqual(requests, [yaker.path]);
  return { result, rechecks };
}

test('Yaker maps the cited line through the exact authorized file version', async () => {
  const { result, rechecks } = await runMenuScenario();
  assert.equal(rechecks, 1);
  assert.deepEqual(result, { status: 'ok', evidence: [yaker.evidence] });
});

test('Yaker drops an in-flight passage after revocation or replacement', async () => {
  for (const change of [{ revoke: true }, { changeRevision: true }]) {
    const { result, rechecks } = await runMenuScenario(change);
    assert.equal(rechecks, 1);
    assert.deepEqual(result, { status: 'ok', evidence: [] });
  }
});

test('Yaker ignores a mismatched revision or unmapped citation', async () => {
  for (const hit of [{ ...yaker.hit, revision: 'publication-1' }, { ...yaker.hit, endLine: 8 }]) {
    const { result } = await runMenuScenario({ hit });
    assert.deepEqual(result, { status: 'ok', evidence: [] });
  }
});

test('Yaker unavailable restricted route never falls back to ordinary search', async () => {
  const { result, rechecks } = await runMenuScenario({ status: 404 });
  assert.equal(rechecks, 0);
  assert.deepEqual(result, { status: 'unavailable', evidence: [] });
});

test('Yaker nullable reference is resolved from the local publication and map', async () => {
  const hit = yaker.wireCases['reference-may-be-null'];
  assert.equal(hit.reference, null);
  const { sourceKey, revision } = hit;
  const document = {
    id: 'aa41ace2-f1da-48fd-abe9-785bb9a65983',
    fileVersion: 'february-version-1',
    sourceKey, revision,
    citationMap: [{ firstLine: 1, lastLine: 1, page: 1 }],
  };
  const request = { ...yaker.request, sourceRevisions: [{ sourceKey, revision }] };
  const resolved = await runMenuScenario({ hit, document, request });
  assert.equal(resolved.rechecks, 1);
  assert.deepEqual(resolved.result, { status: 'ok', evidence: [{
    text: hit.text, documentId: document.id, fileVersion: document.fileVersion, pages: [1],
  }] });

  for (const change of [{ revoke: true }, { document: { ...document, citationMap: null } },
    { document: { ...document, sourceKey: 'unresolvable-source' } }]) {
    const { result, rechecks } = await runMenuScenario({ hit, document, request, ...change });
    assert.equal(rechecks, 1);
    assert.deepEqual(result, { status: 'ok', evidence: [] });
  }
});

test('Yaker fixtures distinguish the submitted-pair count from total UTF-8 bytes', async () => {
  const [pair] = yaker.request.sourceRevisions;
  for (const sample of yaker.wireCases.boundaries) {
    const sourceRevisions = Array.from({ length: sample.repeatSourceRevision ?? 0 }, () => pair);
    const calls = [];
    const result = await searchMenu(async outgoing => {
      calls.push(new URL(outgoing.url).pathname);
      assert.equal(outgoing.method, 'POST');
      const body = await outgoing.text();
      const bytes = Buffer.from(body, 'utf8');
      if (sample.padBodyToBytes) {
        assert.equal(JSON.parse(body).sourceRevisions.length, 0, sample.id);
        const padded = Buffer.concat([bytes, Buffer.alloc(sample.padBodyToBytes - bytes.length, ' ')]);
        assert.equal(padded.length, sample.padBodyToBytes, sample.id);
      } else {
        assert.equal(JSON.parse(body).sourceRevisions.length, sample.repeatSourceRevision, sample.id);
        assert.ok(bytes.length < 65_536, sample.id);
      }
      const payload = sample.code
        ? { error: { code: sample.code, retryable: false, requestId: yaker.wireCases.requestId } }
        : { results: sample.repeatSourceRevision ? [yaker.hit] : [] };
      return Response.json(payload, { status: sample.status });
    }, async () => sourceRevisions, async () => yaker.document);

    const states = { 200: 'ok', 413: 'request-too-large', 422: 'invalid-scope' };
    const evidence = sample.status === 200 && sample.repeatSourceRevision ? [yaker.evidence] : [];
    assert.deepEqual(result, { status: states[sample.status], evidence }, sample.id);
    assert.deepEqual(calls, [yaker.path], sample.id);
  }
});

function providerFixture({ empty = false } = {}) {
  let pending;
  let readUsed = false;
  let now = Date.parse(herd.clock);
  const current = {
    link: true, membership: true, consent: true, grant: true, version: 1,
    sourceAvailable: true, deliveryAvailable: true,
  };
  const authorized = () => current.link && current.membership && current.consent && current.grant;

  return {
    current,
    advance: milliseconds => { now += milliseconds; },
    read(request) {
      if (!authorized() || !isDeepStrictEqual(request, herd.readRequest)) return herd.readResponses.denied;
      if (!current.sourceAvailable) return herd.readResponses.unavailable;
      if (readUsed) return herd.readResponses.denied;
      readUsed = true;
      const source = herd.authority;
      const members = source.members.filter(member => source.selectedMemberKeys.includes(member.key))
        .map(member => ({
          label: member.label,
          entries: member.entries.filter(entry => !empty && entry.day === request.day)
            .map(({ localTime, title }) => ({ localTime, title })),
        }));
      const response = {
        status: members.some(member => member.entries.length > 0) ? 'ok' : 'empty',
        resultRef: 'synthetic-result-1',
        projection: { day: request.day, timeZone: source.timeZone, members, attribution: 'DomusMind Agenda', truncated: false },
      };
      pending = {
        request: { requestId: request.requestId, bindingRef: request.bindingRef,
          destination: request.destination, operation: request.operation, resultRef: response.resultRef },
        version: current.version,
        expires: now + 30_000,
      };
      return response;
    },
    decide(request) {
      if (!current.deliveryAvailable) return herd.deliveryResponses.unavailable;
      if (!authorized() || !pending || now >= pending.expires || pending.version !== current.version ||
          !isDeepStrictEqual(request, pending.request)) return herd.deliveryResponses.denied;
      pending = undefined;
      return { status: 'allow', expiresAt: new Date(now + 5_000).toISOString() };
    },
  };
}

test('Herd gets a minimum projection or authoritative empty, with one delivery decision for either', () => {
  for (const empty of [false, true]) {
    const provider = providerFixture({ empty });
    const read = provider.read(herd.readRequest);
    assert.deepEqual(read, empty ? herd.readResponses.empty : herd.readResponses.ok);
    assert.equal(read.projection.day, herd.readRequest.day);
    assert.equal(read.projection.members.length, 1);
    const entries = read.projection.members[0].entries;
    assert.equal(entries.length, empty ? 0 : 1);
    for (const entry of entries) assert.deepEqual(Object.keys(entry).sort(), ['localTime', 'title']);
    assert.equal(read.resultRef, herd.deliveryRequest.resultRef);
    const decision = provider.decide(herd.deliveryRequest);
    assert.equal(decision.status, herd.deliveryResponses.allow.status);
    assert.equal(Date.parse(decision.expiresAt), Date.parse(herd.deliveryResponses.allow.expiresAt));
    assert.deepEqual(provider.read(herd.readRequest), herd.readResponses.denied);
    assert.deepEqual(provider.decide(herd.deliveryRequest), herd.deliveryResponses.denied);
  }
});

test('Herd cannot select another private destination, operation or date range', () => {
  const provider = providerFixture();
  const destination = { ...herd.readRequest.destination, chatId: '8000999' };
  for (const request of [{ ...herd.readRequest, destination },
    { ...herd.readRequest, operation: 'agenda.write' }, { ...herd.readRequest, through: '2027-01-13' }]) {
    assert.deepEqual(provider.read(request), herd.readResponses.denied);
  }
  provider.read(herd.readRequest);
  assert.deepEqual(provider.decide({ ...herd.deliveryRequest, destination }), herd.deliveryResponses.denied);
  assert.deepEqual(provider.decide({ ...herd.deliveryRequest, resultRef: 'unknown' }), herd.deliveryResponses.denied);
});

test('Herd distinguishes denied from unavailable without projection or result reference', () => {
  const provider = providerFixture();
  provider.current.consent = false;
  assert.deepEqual(provider.read(herd.readRequest), { status: 'denied' });
  provider.current.consent = true;
  provider.current.sourceAvailable = false;
  assert.deepEqual(provider.read(herd.readRequest), { status: 'unavailable' });
  assert.deepEqual(provider.decide(herd.deliveryRequest), { status: 'denied' });
  provider.current.sourceAvailable = true;
  provider.read(herd.readRequest);
  provider.current.deliveryAvailable = false;
  assert.deepEqual(provider.decide(herd.deliveryRequest), { status: 'unavailable' });
});

test('Herd rechecks live authority, projection version, and result expiry after a read', () => {
  for (const mutation of [
    provider => { provider.current.link = false; },
    provider => { provider.current.membership = false; },
    provider => { provider.current.consent = false; },
    provider => { provider.current.grant = false; },
    provider => { provider.current.version++; },
    provider => provider.advance(30_000),
  ]) {
    const provider = providerFixture();
    assert.equal(provider.read(herd.readRequest).status, 'ok');
    mutation(provider);
    assert.deepEqual(provider.decide(herd.deliveryRequest), herd.deliveryResponses.denied);
  }
});
