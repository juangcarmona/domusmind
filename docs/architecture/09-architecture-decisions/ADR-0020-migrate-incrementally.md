---
id: ADR-0020
title: Reach the target incrementally, replacing one running part at a time
status: Proposed
date: "2026-12-23"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0020: Reach the target incrementally, replacing one running part at a time

Renumbered on 23 December 2026; formerly ADR-0030 (`docs/architecture/09-architecture-decisions/ADR-0030-migrate-incrementally.md`). Content unchanged.

The owner selected this direction on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). It is Proposed until the owner accepts it.

## Context

The target ([ADR-0016](ADR-0016-one-dotnet-platform.md), [ADR-0017](ADR-0017-platform-containers.md)) is designed as if for the first time, but the family uses what runs today. The [inventory](../../engineering/platform-443-baseline.md) records these risks:

- some production services read code or configuration from repository checkouts;
- after the power cut of 22 December, three of four supporting services needed manual work;
- DomusMind uses Aspire 13.6, which is no longer supported;
- the agents code is on another Aspire major.

Nobody has measured whether the family gets value: answer time in Telegram, search in Spanish and weekly use.

## Decision

1. **No big-bang rewrite.** Each running part keeps serving until its replacement gives the same results, measured, and can be switched back.
2. **Two preparation steps come first,** because moving repositories would otherwise change production:
   - production runs from release-owned paths, not from repository checkouts;
   - the core moves to a supported Aspire version.
3. **Then the repositories are joined** ([#446](https://github.com/juangcarmona/domusmind/issues/446)):
   - **Herd:** code and history come in, because its .NET code lives on in the agents host.
   - **YAKER:** history comes in as reference only, because its code will be replaced; its repository is archived after the replacement.
   - **infra.homelab** stays private and is never merged.
4. **Then one small end-to-end journey, measured with the family,** for example a question in Telegram answered by Owl with its answer time recorded, before more capabilities are built.
5. **Architecture is documented as far as it is decided:** context, containers and these ADRs now. Each module's components are designed when that module is built.

## Alternatives considered

- **Finish the whole architecture before any move.** It delays the fix for the seams between repositories and documents components that may change once built.
- **Rewrite everything at once.** It is the largest risk to what the family uses today.
- **Import YAKER's code as well.** The code is about to be replaced; importing it adds path collisions and CI work for code that will be deleted.

## Consequences

- For a while the old Rust engine and observer run beside their .NET replacements. Their results are compared before the switch.
- The preparation steps touch production. Each needs its own rollback.
- Value is measured early, so product decisions can change before much is built.

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->
<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
