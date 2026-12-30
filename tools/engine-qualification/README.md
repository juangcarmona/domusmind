# CLI protocol qualification

This opt-in harness captures requests from installed Codex, Claude Code and OpenCode binaries against a synthetic gateway. The default refusal and cancellation scenarios never call a model. A captured request alone is evidence of the client protocol. A separate `core` scenario tests OpenCode through the actual core and an explicitly configured local model.

Provide a private manifest containing a locally available Node runtime image pinned by content ID and three reviewed native executable artifacts:

```json
{
  "image": "sha256:<64 hexadecimal characters>",
  "engines": {
    "codex": { "path": "/absolute/path/codex-native", "version": "<exact version>", "sha256": "<64 hexadecimal characters>" },
    "claude": { "path": "/absolute/path/claude-native", "version": "<exact version>", "sha256": "<64 hexadecimal characters>" },
    "opencode": { "path": "/absolute/path/opencode-native", "version": "<exact version>", "sha256": "<64 hexadecimal characters>" }
  }
}
```

After the repository's storage admission check:

```sh
node tools/engine-qualification/capture-engine-protocols.mjs /private/manifest.json /private/new-evidence.json
node tools/engine-qualification/capture-engine-protocols.mjs /private/manifest.json /private/new-cancellation-evidence.json cancel
```

The runner verifies artifact hashes, copies the binaries into task-owned scratch space and launches each with a fresh private home. The container runs as UID 10000, with a read-only root, no capabilities, no privilege escalation, fixed memory/process/CPU limits and no network except its own loopback. Only the executable and capture script are mounted; owner homes, credentials, repositories and Docker sockets are absent. Configuration and output are bounded and temporary. OpenCode uses its private standalone server.

The result records the actual binary version, request paths, streaming flags, model identifiers, credential presence, event types and inspected container limits. The cancellation scenario opens an inference stream, terminates its client and verifies that the container stopped. It excludes request contents, credentials and raw protocol output. A startup diagnostic is retained only when no inference request was sent. The new evidence file is owner-readable. Containers and owned binary copies are removed before the runner returns; evidence remains for review. Existing runtime images are retained.

Real-provider/core qualification, production process cancellation, resident installation and remote-execution admission are separate gates in the owning architecture and issue #659. Do not copy a personal login into the manifest or infer success from a CLI exit code.

## Explicit local-core exercise

`OpenCodeCoreCompatibilitySmoke` creates an isolated operator work item, a private Unix-socket broker and one synthetic file. Set `DOMUSMIND_ENGINE_CORE_LIVE=1`, `DOMUSMIND_TEST_POSTGRES` to a disposable database server, `DOMUSMIND_REAL_MODEL_ENDPOINT` to the approved loopback endpoint, `DOMUSMIND_REAL_MODEL`, `DOMUSMIND_OPENCODE_BINARY` to the reviewed native 2.1.0 artifact and `DOMUSMIND_ENGINE_IMAGE` to the pinned local image ID. Run:

```sh
dotnet test tests/backend/DomusMind.Api.Tests -c Release --filter FullyQualifiedName~OpenCodeCoreCompatibilitySmoke
```

The fixture supplies `coreBridge` in the private manifest: its owned `model.sock`, a random per-run key, a fixed model and `observation.json` containing only a synthetic identifier. Only that file may be read. The broker retains the work token and forwards only nonstreaming chat calls to the core; the container receives a model-only nonce. `chat-core-bridge.mjs` buffers the core's accounted completion and emits Chat Completions SSE, preserving function-call IDs, termination and usage. This is a qualification adapter, not production streaming support.

The check requires a real read/tool-result loop, transfer of the synthetic identifier, non-stub local model receipts with token accounting, refusal of another key/model and refusal after work cancellation. Conversation quality remains owner-run. `DOMUSMIND_ENGINE_CORE_EVIDENCE` optionally retains a new owner-readable receipt and diagnostic attempt; these include the parsed final answer for the synthetic exercise, never raw protocol/reasoning streams or credentials. All other scratch data is removed.
