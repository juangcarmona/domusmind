---
id: UC-GIVE-STANDING-PERMISSION
type: use-case
title: "Let agents do a small thing without asking again"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-STANDING-PERMISSION
  - BR-FAMILY-ACTION-CONFIRMATION
uses-terms:
  - TERM-STANDING-PERMISSION
---

## Goal

Stop answering the same question every week.

## Trigger

An adult says "from now on, do it without asking", or accepts such a proposal from Owl.

## Preconditions

The member is an adult who may make that change.

## Main Flow

1. Owl shows exactly what it will do, its limits and how to stop it.
2. The adult confirms once.
3. When the moment comes, the agent makes the change and Owl says so, with Undo.
4. Any adult asks which permissions exist and withdraws one.

## Alternative Flows

- An adult undoes the same change more than once: Owl asks whether to keep the permission.

## Failure Conditions

- The change cannot be undone, or is never allowed: Owl refuses and keeps asking each time.
- A child asks for it: Owl refuses and says that an adult can.
- The permission was withdrawn a moment before: nothing changes.

## Postconditions

Every change made without asking has an adult who allowed it.
