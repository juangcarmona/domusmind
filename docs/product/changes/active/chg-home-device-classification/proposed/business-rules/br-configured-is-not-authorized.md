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
- Authorizing discovery of a home's catalogue also authorizes showing the Home Assistant names of its devices and entities to that household's managers. No separate review is needed for the names. It authorizes no reading of states.
- Disabling a connection or revoking its permission takes effect before the next operation and before any unfinished result is shown.
- Addresses and credentials MUST NOT appear in prompts, agent inputs, results or logs.
- Observing a home, device or node gives no permission to change it. For homes, BR-HOME-ACCESS says what connecting one allows.

## Rationale

A working credential says that access is possible. It does not say that it is allowed.

The owner decided on 28 December 2026 that the names of devices come with the catalogue. A manager who sees only technical identifiers cannot tell devices apart, and a separate review for names added a step without protecting anything that the catalogue authorization does not already disclose.

## Examples

- An update adds an operation to Home Assistant. Agents cannot use it until someone reviews it.
- The operator authorizes discovery of a home's catalogue. The manager sees "Ceiling light" next to its technical identifier without another review, but no state can be read until state reading is reviewed and verified.

## Exceptions

None.
