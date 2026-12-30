---
id: UC-ASK-OPERATOR-SURICATA
type: use-case
title: Ask Suricata about the selected node
status: active
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-OPERATOR-NODE-DIAGNOSIS
  - BR-MACHINE-CHANGES
---

## Goal

Understand the selected machine from attributable read-only observations in a private conversation.

## Trigger

The operator asks Suricata a technical question in its private web conversation.

## Preconditions

The operator owns the configured Suricata profile. One enrolled, enabled node is selected and its reading permissions have been reviewed.

## Main Flow

1. The operator opens Suricata and sees the selected node and its read-only scope.
2. The operator asks a question. The product admits work only for that operator and that profile.
3. Suricata requests the allowed readings. The node independently permits or refuses them.
4. The operator receives an answer with evidence source, observation time and explicit missing evidence.

## Alternative Flows

- The operator cancels pending work: it stops and no late answer is published.
- The node has not answered yet: the conversation shows pending work within the request's deadline.

## Failure Conditions

- Another account asks or opens the result: access is refused without disclosing the conversation.
- Permission is revoked or the node is disabled: further reads and successful completion are refused.
- The node cannot provide recent evidence: the answer states what is unknown.
- The question asks for changes or another node: no such action runs.

## Postconditions

The node was not changed by diagnosis. The result remains private to its operator.
