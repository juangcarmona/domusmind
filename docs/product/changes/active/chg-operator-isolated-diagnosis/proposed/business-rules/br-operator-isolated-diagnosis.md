---
id: BR-OPERATOR-ISOLATED-DIAGNOSIS
type: business-rule
title: The operator explicitly requests an isolated evidence diagnosis
status: active
applies-to:
  - BC-HOMES-AND-OPERATION
---

## Rule

- The configured platform operator may explicitly request an isolated diagnosis from their own Suricata in its private conversation. It is a separate profile: a reading-only request, family agent, ordinary personal assistant or another account never gains execution authority.
- The first profile uses one selected enrolled node as both the observed node and the executor. The current operator permission, reviewed central grants and the node's independent policy must all allow the profile and its memory, load and uptime readings. A question cannot choose another node, executable, path, engine version or provider.
- Diagnosis needs no machine-change confirmation. The qualified engine receives only the attributable reading bundle in a read-only evidence workspace, with private bounded runtime state. It cannot change a repository, host files or services, access household content, inherit an owner's login, or reach a model outside the core. The first profile processes locally.
- Each request has a bounded execution with an attributable history. The operator sees its observed progress, selected node, executor, engine/version, evidence sources and times, and final outcome. The engine's interpretation stays distinct from the node's facts; missing evidence never establishes health. Model calls use the same work budget and the core's accounting.
- Cancellation requests a stop. The product confirms cancellation only after the process has stopped; unconfirmed effects or lost connectivity remain Unknown. Revoking permission, disabling the node, changing the owner/profile or losing current work authority blocks further model calls and publication of a late successful answer.
- Duplicate delivery, node restart, loss of a lease or an ambiguous receipt never starts the same execution again automatically. Recovery preserves the execution's identity and unconfirmed state. An uncertain result requires a new explicit operator request to run again.
- An unqualified engine, incompatible version, unavailable isolation, exhausted capacity or refused local policy causes a visible refusal. The product does not replace the engine, import a login, widen permissions or bypass the core. Questions and results remain private to the requesting operator.

## Rationale

The owner approved the phased operator-agent design, its product and architecture integration and unattended implementation on one integration branch on 29 December 2026. Phase 4 is issue #660 under #656. Phase 3 qualified OpenCode 2.1.0 through the existing core with a bounded adaptation; other engines remain unavailable until qualified.

## Examples

- The operator explicitly requests an isolated diagnosis of the selected node. Suricata returns node observations and the qualified engine's bounded interpretation with provenance.
- A reading-only Suricata claim cannot start that job.
- The connection is lost after reservation. The result remains Unknown and recovery does not launch another engine.

## Exceptions

None.
