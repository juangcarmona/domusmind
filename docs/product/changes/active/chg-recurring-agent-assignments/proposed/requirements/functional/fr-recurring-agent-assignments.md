---
id: FR-RECURRING-AGENT-ASSIGNMENTS
type: functional-requirement
title: Schedule and manage an authorized recurring agent assignment
status: draft
derived-from: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
verification:
  - scenario-ref: SB-ASSIGNMENT-SHARED-AGENDA
  - scenario-ref: SB-ASSIGNMENT-AGENDA-FALLBACK
  - scenario-ref: SB-ASSIGNMENT-AUDIENCE-CHANGED
  - scenario-ref: SB-ASSIGNMENT-REVIEW-CHANGED-SCOPE
  - scenario-ref: SB-ASSIGNMENT-GROUP-AUTHORITY
  - scenario-ref: SB-ASSIGNMENT-QUIET-HOURS
  - scenario-ref: SB-ASSIGNMENT-MISSED-RUN
  - scenario-ref: SB-ASSIGNMENT-WEB-LOOKUP
  - scenario-ref: SB-ASSIGNMENT-TRY-NOW
  - scenario-ref: SB-ASSIGNMENT-SOURCE-REVOKED
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Requirement

DomusMind MUST accept a free-text assignment proposal in Chats or Telegram. It MUST present the source scope, timing, agent and intended recipients before enabling it. One confirmation MUST cover future eligible editions until a material scope change, pause, deletion, or loss of authority stops them. The requester MUST manage and inspect the assignment in Agents, including recent results, private preview, pause, resume, editing and deletion.

The first delivery MUST produce one authorized daily Agenda briefing in the verified family group and fall back to the complete plain list whenever only the Agenda read can be trusted. The later public-web delivery MUST use the same assignment flow and cite public facts under BR-WEB-LOOKUP and FR-WEB-LOOKUP.

## Rationale

The same delegated read and publication can recur without people repeating either its instructions or its confirmation.
