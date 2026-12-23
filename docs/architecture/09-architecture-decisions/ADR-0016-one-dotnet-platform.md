---
id: ADR-0016
title: Build DomusMind as one platform in .NET
status: Proposed
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0016: Build DomusMind as one platform in .NET

Renumbered on 23 December 2026; formerly ADR-0026 (`docs/architecture/09-architecture-decisions/ADR-0026-one-dotnet-platform.md`). Content unchanged.

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), after a challenge of the course so far. It is Proposed until the owner accepts it. Once accepted it supersedes archived [ADR-0019](archive/ADR-0019-compose-independent-platform-products.md) and, together with [ADR-0017](ADR-0017-platform-containers.md), archived [ADR-0024](archive/ADR-0024-integrated-platform-and-runtime-boundaries.md).

## Context

The owner asked for the architecture to be designed as if for the first time, from the accepted product model. Earlier ADRs, arc42 text and the rules in `AGENTS.md` are evidence of what runs today, not constraints.

Herd and YAKER are no longer separate systems. Their capabilities, agents and knowledge, are parts of DomusMind.

Facts from the [platform inventory](../../engineering/platform-443-baseline.md) and the source on 23 December 2026:

- The household core has about 192,000 lines of .NET and 34,000 of web TypeScript, with tests and a production history.
- The agents code has about 10,000 lines of .NET and 1,000 of Rust (the node observer). It started on 10 December.
- The knowledge engine has about 5,500 lines of Rust. It started on 18 December, and its index is almost empty.
- The main cost of working across repositories is at the seams: contracts copied by hand, one of them already out of step, and parallel sessions for one change.
- Restricted search averages 13 ms with today's data. No measured need calls for a second language for speed.

## Decision

1. **One product, one repository, one language.** Every program that DomusMind builds is .NET: the core, the agents host and the node program. The web app stays TypeScript.
2. **Contracts between programs are shared .NET types,** compiled into every side. They are not copied by hand.
3. **Knowledge becomes .NET inside the core** ([ADR-0017](ADR-0017-platform-containers.md)). It is built from maintained .NET libraries where they fit (ingestion, embeddings, vector search, agent memory), and DomusMind writes only what they lack. Which libraries is still to be evaluated. It keeps the rules the Rust engine already settled: withdrawn content stays withdrawn after a restore, and a retirement survives an older database.
4. **The node program is .NET compiled with Native AOT** ([ADR-0019](ADR-0019-reach-machines-through-an-outbound-node-program.md)).
5. **Rust code is retired after replacement.** The running Rust engine and node observer stay in service until their .NET replacements give the same results ([ADR-0020](ADR-0020-migrate-incrementally.md)).

## Alternatives considered

- **Everything in Rust.** It would rewrite the 192,000-line core and the agents. The agent, MCP and model SDKs are most mature in .NET and Python. It is the most expensive and riskiest path.
- **Keep two languages (core and agents in .NET, knowledge and nodes in Rust).** It keeps two toolchains, two CI paths and hand-copied contracts, which is the pain this change removes, for no measured gain.
- **Keep the node program in Rust only.** Rust gives a smaller footprint and self-applied Landlock and seccomp. The machines are home servers and laptops, where tens of megabytes do not matter, and systemd can apply the same confinement from outside. One language wins.

## Consequences

- One toolchain, one CI and one Aspire composition. Contract drift between programs becomes a compile error.
- About 6,500 lines of Rust are rewritten. The knowledge engine's journal and retirement rules must be ported with tests before the Rust engine retires.
- The node program depends on systemd, or the platform equivalent on Windows and macOS, for its confinement.
- Herd's ADR 001 and YAKER's `CON-INDEPENDENCE`, which declared independent products, are superseded.

## References

- [Platform inventory](../../engineering/platform-443-baseline.md)
- [ADR-0017: Containers](ADR-0017-platform-containers.md)
- [Native AOT deployment](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
