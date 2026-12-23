---
id: BC-HOMES-AND-OPERATION
type: bounded-context
title: "Homes and platform operation"
status: draft
---

## Responsibility

Owns connections to external systems, what the family may read and use in its homes, and the observation and recovery of the platform.

## Language

An **integration connection** links an external system. A **security device** is one whose wrong use can let someone in or cause harm.

## Boundaries

- Owns no household record, membership or document permission.
- Host addresses, credentials and secrets are kept by the private infrastructure authority and never appear in definitions, prompts or results.
- Machines are observed. Only the operator's own agents change them, after a confirmation.

## External Relationships

- Home Assistant keeps homes, devices, their state and their automations. This context asks it to read or act only for a member's request.
- Agents use a connection only for operations that were allowed to them.
