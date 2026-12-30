---
id: BR-OPERATOR-NODE-DIAGNOSIS
type: business-rule
title: Suricata reads one node only for its operator
status: active
applies-to:
  - BC-HOMES-AND-OPERATION
---

## Rule

- Suricata is the platform operator's own technical agent, separate from family agents and ordinary personal assistants. Only its configured owner, currently recognized as a platform operator, can ask it questions and read its results in a private web conversation.
- The first profile reads memory, load and uptime on one explicitly selected node. The operator's permission and the node's independent policy must both allow every reading. A question cannot select another node or widen this profile.
- Asking for a reading needs no change confirmation. Suricata cannot change a machine, propose or confirm an action, delegate, or read family documents, conversations or home devices through this profile.
- Each answer identifies its node, evidence source and observation time. Missing, stale, refused and unreachable evidence remain explicit; they never establish health.
- Revoking node permission, changing the owner or profile, disabling the node, or cancelling the request prevents subsequent tool calls and publication of a late successful answer. A cancelled request stays cancelled after restart.
- Technical questions and results remain with their requesting operator. Being a household adult or manager grants no access. Models are reached through the core and this first profile uses local processing only.

## Rationale

The owner approved the phased design and requested Suricata with read-only access to one node on 29 December 2026 in issue #657. Machine authority and household authority remain independent under BR-MACHINE-CHANGES.

## Examples

- The configured operator asks how the selected node is doing and receives memory, load and uptime observations with their sources and times.
- Another household member cannot open that conversation or ask Suricata to inspect a machine.
- A request to restart a service causes no machine change.

## Exceptions

None.
