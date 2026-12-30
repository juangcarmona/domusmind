# CLI protocol qualification

This opt-in harness captures requests from installed Codex, Claude Code and OpenCode binaries against a synthetic refusing gateway. It never calls a model. A captured request is evidence of the client protocol, not of compatibility with the core or successful tool execution.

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
