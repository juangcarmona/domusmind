---
id: CHG-TELEGRAM-HOUSEHOLD-TIME-ZONE-SETUP
type: product-change
title: Confirm a missing household time zone in Telegram Settings
status: superseded
base-revision: a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7
operations:
  add: []
  modify:
  - UC-TELEGRAM-CONFIGURE-JOB
  remove: []
---

## Problem

A verified group may already have a legacy Agenda summary with a time zone even though the household has no official zone. The household read card then sends the manager to a different settings page before they can finish setup.

## Intended Product Outcome

In the same Telegram card, the manager explicitly confirms the missing household IANA time zone. The card can suggest the zone of the one enabled legacy Agenda delivery. With no unique candidate, the manager enters or selects the zone directly.

## Rationale

Use the household setting as the authority for civil dates. Keep confirming that setting distinct from authorizing a destination or enabling publication.

## Affected Product Areas

The verified-group setup in Telegram Settings and the initial Family time zone confirmation. The proposed flow also specifies which routines and meals the direct day reply and the shared summary include. Routine scope and the meal plan's affected-household setting describe applicability. Separate access rules determine who can read the Agenda.

## Open Questions

Review this setup route before applying the Product Change. The current candidate saves the zone first and reloads the card. The manager then separately activates any household reads or publication they choose. An activation error leaves the confirmed zone visible and the access or schedule in its last committed state.

## Product Acceptance

From the same card, a manager in a household without an official zone sees the single Madrid delivery, confirms the suggested zone and can continue to grant read access. The legacy delivery and its occurrence history stay intact. Another manager can repeat the same confirmation, while a different concurrent confirmation requires review of the stored zone. Without a unique suggestion the field starts empty. A member without manager authority cannot confirm the zone.

## Out of Scope

Editing a previously confirmed zone from this card, changing publication or audience rules, and inferring a zone from the browser or server.

## Delivery tracking

<https://github.com/juangcarmona/domusmind/issues/391>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
