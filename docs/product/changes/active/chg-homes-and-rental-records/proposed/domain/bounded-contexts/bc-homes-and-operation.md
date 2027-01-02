---
id: BC-HOMES-AND-OPERATION
type: bounded-context
title: "Homes and platform operation"
status: draft
---

## Responsibility

Owns connections to external systems, dwelling device catalogues and control, supported dwelling automation management, and the observation and recovery of the platform. Refers to dwelling records owned by Household Assets.

## Language

An **integration connection** links an external system. A **security device** is one whose wrong use can let someone in or cause harm.

## Boundaries

- Owns no household record, membership or document permission.
- Host addresses, credentials and secrets are kept by the private infrastructure authority and never appear in definitions, prompts or results.
- Machines are observed. Only the operator's own agents change them, after a confirmation.

## External Relationships

- Home Assistant keeps device integration, states and local automation execution. This context exposes authorized reads, actions and automation management through DomusMind.
- Agents use a connection only for operations that were allowed to them. Local monitoring follows CHG-LOCAL-SURVEILLANCE.
