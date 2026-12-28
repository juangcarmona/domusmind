---
id: JRN-CHAT-REVIEW-HOUSEHOLD-ACTION
type: journey
title: Review a historical household Chat action
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-CHAT-ASK-ASSISTANT
  - use-case: UC-INBOX-CAPTURE-AND-REVIEW
  - use-case: UC-CALENDAR-SCHEDULE-PLAN
provenance:
  source: 'UC-CHAT-ASK-ASSISTANT; UC-INBOX-CAPTURE-AND-REVIEW; BR-CHAT-ASSISTANT-READ-ONLY; BR-INBOX-REVIEW-AND-EXECUTION; CHG-CONVERSATIONAL-ASSISTANT; product owner, 2026-11-14: "Las tres recomendadas" (CHG-STATE-MODEL-COMPLETION)'
  confidence: high
  recovered-from: documentation
---

## Intended Outcome

A member can recover the context for an earlier Plan proposal and see whether it was applied.

## Entry Conditions

The member has access to the retained conversation and note records.

## Journey Narrative

1. Open an authenticated link to the archived conversation and review the original request.
2. Open the notes archive to review the retained proposal and its decision.
3. Check any resulting Plan in Agenda under its usual access rules.

## Variants and Branches

An archived proposal may be pending, rejected or applied. Its recorded lifecycle and audit remain readable. The archives do not retry an action or accept a new confirmation.

## Completion Conditions

The member can distinguish the recorded request, proposal decision and any resulting household commitment.
