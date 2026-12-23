---
id: LC-FAMILY-ACTION-OFFER
type: domain-lifecycle
title: "Family action offer lifecycle"
status: draft
subject: TERM-FAMILY-ACTION-OFFER
states:
  - id: OFFERED
    title: Offered
    initial: true
  - id: APPLIED
    title: Applied
    terminal: true
  - id: CANCELLED
    title: Cancelled
    terminal: true
  - id: EXPIRED
    title: Expired
    terminal: true
  - id: REFUSED
    title: Not applied
    terminal: true
transitions:
  - id: CONFIRM
    title: Confirm and apply the change
    from: [OFFERED]
    to: APPLIED
    trigger: The member who asked, or a person who may accept an agent's proposal, confirms and every current check passes
    initiated-by: [ACT-HOUSEHOLD-MEMBER]
    governed-by: [BR-FAMILY-ACTION-CONFIRMATION]
    realized-by: [UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION]
  - id: CANCEL
    title: Cancel the offer
    from: [OFFERED]
    to: CANCELLED
    trigger: The member who asked, or a person who may accept an agent's proposal, declines
    initiated-by: [ACT-HOUSEHOLD-MEMBER]
    governed-by: [BR-FAMILY-ACTION-CONFIRMATION]
    realized-by: [UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION]
  - id: EXPIRE
    title: Let the offer expire
    from: [OFFERED]
    to: EXPIRED
    trigger: The offer's time limit passes without a decision
    governed-by: [BR-FAMILY-ACTION-CONFIRMATION]
  - id: REFUSE
    title: Refuse a change that is no longer valid
    from: [OFFERED]
    to: REFUSED
    trigger: The member confirms but the audience, policy, permission or target changed, the service recovered from an outage, or the owning area rejects the change
    governed-by: [BR-FAMILY-ACTION-CONFIRMATION, BR-TELEGRAM-CLOSED-AUDIENCE]
    realized-by: [UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION]
---

## Purpose

Separate what a member was offered from what changed in the household.

## Invariants

Only Applied corresponds to a household change, and it corresponds to exactly one. Every state except Offered is final. A corrected request creates a new offer.

## State Semantics

Offered means the product is waiting for the member who asked, or for a person who may accept an agent's proposal, and nothing has changed. Applied means the owning area completed the whole change. Not applied means the member decided, but the change was no longer valid and nothing changed.

## Transition Semantics

Repeating a confirmation returns the recorded result. Confirming after expiry changes nothing and invites a new request.

## Boundaries

Delivery of the receipt has its own outcome (TERM-TELEGRAM-DELIVERY-OUTCOME). A Plan or List Item keeps its own lifecycle afterwards. Unlike an Inbox proposal, an offer cannot wait for another day or be decided by another member.
