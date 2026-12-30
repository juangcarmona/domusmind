---
id: UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
type: use-case
title: Request an isolated diagnosis of the selected node
status: active
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
  - BR-OPERATOR-NODE-DIAGNOSIS
  - BR-MACHINE-CHANGES
---

## Goal

Obtain a bounded technical interpretation of attributable machine observations without granting the engine machine-change or household authority.

## Trigger

The operator explicitly chooses isolated diagnosis in Suricata's private conversation.

## Preconditions

The operator owns the configured profile. One enabled enrolled node, its reviewed grants and independent policy admit the qualified engine/profile and the selected readings.

## Main Flow

1. The operator sees the fixed node, available engine and read-only scope, then submits a technical question for isolated diagnosis.
2. The product admits separate bounded work for that operator and profile. The node independently reserves the execution and checks its permissions and capacity.
3. The node obtains memory, load and uptime observations and supplies only that evidence, with source and time, to the isolated engine.
4. The engine reads the evidence and reaches its locally processed model through the core. The product records attributable progress and model accounting.
5. The operator receives the observed outcome, evidence provenance and the engine's interpretation in the private conversation.

## Alternative Flows

- The operator cancels: the product requests a stop and reports cancellation after the process is confirmed stopped.
- The node or core restarts: the existing execution is reconciled with its journal and process; it is not started again.

## Failure Conditions

- Another account, a family/personal agent or a reading-only claim requests execution: access is refused.
- The profile, grants, engine version, isolation or capacity do not permit the run: no engine starts and the refusal is explicit.
- Evidence cannot be obtained under the selected permissions: no successful diagnosis is invented.
- Permission is revoked or the request loses authority: further model calls and late successful completion are refused.
- Connectivity or a receipt is lost: unconfirmed outcome is Unknown and no automatic second execution runs.

## Postconditions

No shared repository, host file or service has been changed. The operator retains an attributable private outcome; recovery state is preserved whenever completion or process termination is unconfirmed.
