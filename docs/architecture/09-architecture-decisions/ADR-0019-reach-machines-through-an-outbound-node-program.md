---
id: ADR-0019
title: Reach machines through an outbound node program, not SSH
status: Accepted
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0019: Reach machines through an outbound node program, not SSH

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). The owner accepted it on 23 December 2026. The [node program components](../05-building-block-view/platform-node-components.md) draw it.

Decision 3 is extended by [ADR-0033](ADR-0033-run-reviewed-recipes-and-open-work-on-nodes.md): an approved recipe runs again without a new confirmation, and open work applies the exact change that the operator confirmed.

## Context

The product lets the platform operator observe machines and lets only the operator's own agents change them, each change confirmed once. Every read must be allowed both by the operator's permission and by the machine's own policy.

A read-only node observer already runs: written in Rust, it calls the platform outbound over mutual TLS with a certificate per machine, applies a node-local policy and has no shell, Docker or root access. It cannot act yet. Prometheus and Loki already collect metrics and logs.

## Decision

1. **One node program per machine,** in .NET with Native AOT ([ADR-0016](ADR-0016-one-dotnet-platform.md)). It opens no inbound port: it calls the core to collect requests and return results.
2. **Each machine has its own certificate identity and its own local policy.** The policy lists what may be read and which actions may run. Anything else is refused on the machine, whatever the core asks.
3. **Actions are a closed list,** such as restarting a named service. Each action is confirmed once by the operator before the core issues it. Model text never supplies commands, paths or arguments outside the list.
4. **Confinement is applied from outside the program,** with systemd sandboxing on Linux: read-only file system, no new privileges, a system-call filter and outbound network only to the core. Windows and macOS need an equivalent before the program runs there.
5. **Mutual TLS is end to end.** Nodes reach the core on a hostname of their own where the HTTPS edge passes TLS through without terminating it, so only the core sees the node's certificate.
6. **Metrics and logs are read from Prometheus and Loki.** The node program does not duplicate them.

## Alternatives considered

- **SSH from the core host.** SSH gives a shell, so the machine cannot limit what is run. One key on the core host would open every machine, and every machine needs an inbound port. It breaks the product rule that each machine's own policy decides.
- **Keep the Rust observer.** It works, but keeps a second language ([ADR-0016](ADR-0016-one-dotnet-platform.md)). It stays in service until the .NET program gives the same results.

## Consequences

- A compromised core cannot run arbitrary commands on a machine; at worst it can request listed actions that the machine allows.
- New actions need a change to the machine's policy as well as to the core.
- The node program must be installed and enrolled on each machine. Enrolment and certificate renewal are operations work.

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612" -->
<!-- pdac:cite id="FR-NODE-OBSERVATIONS" digest="sha256:afba9caeea95b0eb38fadd41e6fb163fe599795b0bc6351304e1964f89db2b43" -->
