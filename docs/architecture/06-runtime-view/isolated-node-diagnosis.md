---
title: Isolated node diagnosis and recovery
description: Phase 4 runtime design for an explicitly requested evidence-only operator execution.
---

# Isolated node diagnosis

This is the implementation target of [#660](https://github.com/juangcarmona/domusmind/issues/660), governed by BR-OPERATOR-ISOLATED-DIAGNOSIS and the [component design](../05-building-block-view/operator-agents-and-remote-execution.md). It is not evidence of a deployed executor. ADR-0019 keeps the node outbound-only; ADR-0022 derives tool authority from current work; ADR-0028 keeps model routing and accounting in the core.

## Admission and delivery

1. The authenticated configured operator explicitly selects isolated diagnosis in their private Suricata conversation. Platform records a distinct work kind; the reading-only profile cannot select its tool. The first target and executor are the same configured enrolled node. One logical execution ID belongs to one root request, independently of delivery generations.
2. Operation checks the current work, owner/profile revision, enrolled node, central execution grant and the three reading grants. It records the immutable profile, engine/version, root authority and deadline. Disabled or unqualified profiles refuse without another engine or node fallback.
3. A versioned execution poll runs independently of the ordinary request poller. Node policy separately permits the execution profile and the three readings. A bounded local reservation precedes process creation. The node collects the attributable read-only evidence bundle; it never receives arbitrary commands, paths or model credentials from task text.
4. A fixed launcher admits the reviewed runtime and mounts. The untrusted CLI receives only the evidence file, private bounded scratch and a model-only socket. Machine identity, execution journal, control socket and launcher permissions stay outside that sandbox. The worker has no Docker socket or broad sudo permission. Installation must provision and qualify that boundary before enabling the profile.
5. The trusted worker renews the generation-fenced lease and forwards model requests through node mTLS. The core derives the parent work from the execution record, rechecks permission, fixes the local model and charges its existing budget. OpenCode's qualified adapter buffers nonstreaming core responses into its required SSE contract. Codex and Claude Code remain unavailable.
6. Numbered events report observed progress, not raw reasoning. The final interpretation is a bounded private artifact, distinct from the original observations. Publication rechecks the owner, profile, grants and root authority.

For the first profile, admission uses a node readiness receipt no older than 15 seconds, a 15-second renewable execution lease and a 60-second hard runtime, further bounded by the root request deadline. Readiness is node registry metadata, not a grant. Missing or stale readiness produces a recorded refusal; it does not remove access to the owner's already recorded progress. Local expiry uses monotonic elapsed time, capped by the lease duration even if the wall clock moves backwards. The first fixed resource envelope is one concurrent engine, one CPU, 1 GiB RAM and 128 processes, with private home/tmp bounds matching the qualified adapter; resident qualification must witness the installed envelope.

## Fixed launcher and worker boundary

The launcher's private Unix socket authenticates the node's OS identity with peer credentials. It accepts a typed execution ID, generation, fixed profile, immutable digest, bounded question and the three original observations. It accepts no host path, executable, image, mount, provider URL or command argument. The launcher creates its own private staging files from those bytes; it never binds a node-supplied path into a privileged runtime. This also applies to the model socket: its mounted inode belongs to launcher staging, so a caller cannot substitute the host's Docker socket through a symbolic link.

The launcher pins the native engine, worker artifact and runtime image. The node and container receive no Docker socket or administrative credentials. A read-only root, dropped capabilities, no privilege escalation, UID 10000, private bounded home/tmp and a network-none namespace contain the CLI. Its fixed initial prompt reads the question and facts from the one read-only evidence file; the private question is absent from process arguments. Docker logging is disabled. The worker parses a bounded stream in memory and retains only final public text, never raw reasoning or tool output as telemetry.

A fixed transient systemd unit bounds the attached runtime independently of the launcher process. `RuntimeMaxSec` ends the attach process; `ExecStopPost` explicitly kills the one deterministic container. Killing a Docker client alone does not establish that its container stopped. A separate monotonic lease watchdog stops earlier when the node connection or lease is lost. Every final stop classification still checks the runtime's actual state. The user manager can qualify this mechanism on disposable resources; the resident system manager, distinct OS identities and installation confinement need their own qualification.

The node retains its machine key and forwards only the execution's model requests over mTLS. The core derives the parent work and generation from Operation's record, fixes the stored local model and reuses ModelGateway's accounted completion flow. The CLI knows only the fixed `diagnosis` alias. Each completion is capped at 2048 output tokens, under the root budget. A disconnected model caller retains a charged-attempt receipt with unknown token usage. No provider credential or work token is mounted into the CLI.

## Local reservation and outbox

The node's private persistent execution directory is provisioned outside CLI mounts. Each execution uses a GUID-derived directory, one exclusive writer lock and an intent written with create-new semantics before launch. The intent binds the immutable specification digest and first lease generation. Flush the file and containing directory before declaring a new reservation durable. The Linux filesystem must support those operations; failure refuses launch.

`DomusMind.Node.Execution` holds only the durable filesystem and local transport primitives shared by the node and fixed launcher. Each process owns a separate private journal; neither journal is mounted into the CLI. This library knows no core module, machine credential, model provider or container-control API.

A reservation already present, empty, partially written or unreadable never grants another launch. A higher delivery generation does not reset local intent. Reconcile the stable process/container identity, then preserve its confirmed result or report Unknown. A surviving process may be stopped; it is never replaced automatically. Local reservation is not a claim of exactly-once external effects or resilience to lost storage.

Progress events are individually bounded, monotonically numbered files. Write a new private temporary file, flush it, rename to its final sequence and flush the directory. Acknowledgements advance only over existing events; acknowledgement loss replays the same sequence. Keep committed events for recovery until explicit terminal cleanup. Capacity is a hard admission limit, not a reason to discard unacknowledged history. Unexpected files, gaps, corrupt records or an uncertain write refuse further writes and require reconciliation.

Core event identity compares source timestamps as UTC microseconds, matching PostgreSQL precision. A replay of the original higher-precision node timestamp must still match after database reload. Private final evidence is retained as bounded immutable text, preserving exact artifact replay comparison; its original observation timestamps stay in the evidence contract.

## Cancellation and interruption

Cancellation or revocation blocks new model requests immediately. The local worker requests termination of the whole runtime. Only an observed stopped process permits Cancelled; a lost connection, failed stop or missing receipt is Unknown. Lease expiry also stops locally, with an independent maximum runtime as a final bound. Regular node readings and event delivery must remain responsive during this work.

Retain the journal and evidence when execution or cleanup is uncertain. Remove disposable scratch only after termination and after checking mounts, service references and artifact retention. Initial resident provisioning and certificate continuity remain separate qualification gates; ephemeral development experiments do not satisfy them.

## Qualification observed on 30 December 2026

The native AOT launcher and worker ran the pinned OpenCode 2.1.0 artifact under the fixed container envelope and a disposable user-manager systemd guard. The CLI recovered a synthetic identifier available only inside the read-only evidence file. The actual local Core model gateway recorded three calls and 5,487 tokens. Repeating the same execution with a higher generation did not launch another CLI. A separate execution was cancelled while waiting for its model response; the launcher reported Cancelled only after inspecting a stopped container. The qualification removed its containers, transient units and private installation afterwards.

This verifies the launcher/worker protocol, adapter, accounted model conduit, duplicate refusal and process stop together. The test supplies parent operator/node authority and renewals through declared stand-ins; it does not exercise the node mTLS execution routes or qualify distinct resident OS accounts. The ordinary node coordinator, joined root cancellation/recovery and resident installation remain separate checks. Earlier experiments failed closed on omitted required null fields and an overlong Unix socket path; regression checks now cover both admission failures.

A later joined qualification ran the native AOT node, native launcher/worker, actual Agents Host, PostgreSQL-backed core authority and real local model together. The node used its enrolled machine certificate over mTLS; the CLI received no work token or provider credential. A first model call was deliberately held before forwarding to the actual provider, while an ordinary uptime request completed and the execution lease renewed. The diagnosis completed with two accounted local calls and 3,523 tokens; its original memory/load/uptime facts retained node source, policy and observation times.

The same qualification cancelled a second request through the private operator API while its model call was held; Cancelled required the stopped runtime receipt. It then killed the native node during a third execution and restarted it with the same certificate and durable state. Recovery reported Unknown with confirmed stop. The original container ID, start time and restart count were unchanged, proving cleanup did not replace or restart it. All three disposable containers, transient units and private launcher installation were removed after the test. The operator web login and distinct resident OS identities remain stand-ins; this is joined ephemeral qualification, not a resident deployment or conversational acceptance.

<!-- pdac:cite id="BR-OPERATOR-ISOLATED-DIAGNOSIS" digest="sha256:98afd25cb9c4ffb31be77293e6ab130ff94c2ffb484efd23c25e9f46c95c713f" -->
