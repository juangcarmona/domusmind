---
id: UC-WEB-ADMINISTER-INSTALLATION
type: use-case
title: "Run the installation from one place"
status: active
primary-actor: ACT-PLATFORM-OPERATOR
governed-by:
  - BR-MACHINE-CHANGES
  - BR-SKILL-ACTIVATION
  - BR-TRIGGER-IS-NOT-PUBLICATION
uses-terms:
  - TERM-WORK-TRIGGER
  - TERM-AGENT-SKILL
  - TERM-INTEGRATION-CONNECTION
---

## Goal

The operator knows whether everything works, what waits for their decision and what has been done. This use case covers Administration as a whole. What each section changes is defined by the use case that owns it.

## Trigger

The operator opens Administration from the account menu.

## Preconditions

The person is signed in and is the platform operator.

## Main Flow

1. Administration opens on its overview, with what waits for a decision and what needs attention.
2. The operator opens one of them and arrives at its section.
3. They act there: on machines (UC-INSPECT-PLATFORM-NODES, UC-ASK-OPERATOR-SURICATA, UC-REQUEST-ISOLATED-NODE-DIAGNOSIS, UC-PREPARE-OPERATOR-REPOSITORY, UC-APPLY-OPERATOR-ARTIFACT), automations (UC-MANAGE-WORK-TRIGGER), agent changes (UC-CHANGE-AGENT-SKILL) or connections (UC-MANAGE-INTEGRATION-CONNECTION).

## Alternative Flows

- Nothing waits and nothing needs attention: the overview says so.
- The operator belongs to no household: they can still open Administration.

## Failure Conditions

- One source of the overview cannot be read: the overview says which, and does not present it as healthy.
- The person is not the operator: Administration is not in their menu, and its address does not open it.

## Postconditions

Opening Administration changed nothing.
