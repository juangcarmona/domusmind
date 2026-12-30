---
id: FR-RECURRING-AGENT-ASSIGNMENTS
type: functional-requirement
title: Schedule and manage an authorized recurring agent assignment
status: draft
derived-from: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
verification:
  - scenario-ref: SB-ASSIGNMENT-DELEGATED-BRIEFING
  - scenario-ref: SB-ASSIGNMENT-USER-PROMPT
  - scenario-ref: SB-ASSIGNMENT-WEEKDAY-WEEKEND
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

DomusMind MUST let a linked member ask their chosen agent in Chats or Telegram to run a prompt recurrently. The member MUST be able to review and edit the exact prompt, including their own criteria. Each eligible run MUST receive that saved prompt. The proposal MUST show the agent, source scope, days and local times, time zone and recipients before activation. It MUST support different local times on different sets of weekdays and ask for an unclear time. One confirmation covers eligible runs within the approved scope. The requester MUST be able to inspect results, try a private preview, edit the prompt and schedule, pause, resume and delete the assignment in Agents.

Every run MUST bind the selected named instance under BR-NAMED-AGENT-INSTANCES and use only its authorized sources and tools for that assignment. A coordinating instance MUST be able to request and combine contributions from its eligible named specialists within the same occurrence and publication scope. An Agenda result MUST use a complete plain list when model output cannot be trusted. A public-web result MUST cite public facts under BR-WEB-LOOKUP and FR-WEB-LOOKUP.

## Rationale

The same delegated read and publication can recur without people repeating either its instructions or its confirmation.
