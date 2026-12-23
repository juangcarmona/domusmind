---
id: BR-CONFIGURED-IS-NOT-AUTHORIZED
type: business-rule
title: "A configured connection is not permission to use it"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Rule

- Configured, enabled, authorized and verified MUST be shown as separate facts for each connection and operation.
- An operation that was not reviewed, or whose behaviour changed since review, MUST be refused until it is reviewed again.
- Disabling a connection or revoking its permission takes effect before the next operation and before any unfinished result is shown.
- Addresses and credentials MUST NOT appear in prompts, agent inputs, results or logs.
- Observing a home, device or node gives no permission to change it. For homes, BR-HOME-ACCESS says what connecting one allows.

## Rationale

A working credential says that access is possible. It does not say that it is allowed.

## Examples

- An update adds an operation to Home Assistant. Agents cannot use it until someone reviews it.

## Exceptions

None.
