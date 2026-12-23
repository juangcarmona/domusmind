---
id: BR-HOUSEHOLD-CONTENT-PROCESSING
type: business-rule
title: "Household content is processed only where the household allows"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Rule

- A family request may be sent to a hosted model only when a manager selected that provider and members can see that choice. Otherwise it is processed locally.
- Household documents, their text and questions about them are processed locally.
- The product MUST NOT switch to another provider outside the order the manager configured. If no allowed provider can answer, the request is unavailable.
- Requests, documents, evidence and answers MUST NOT enter agent operating history, telemetry or logs.

## Rationale

Families share private facts. They need to know where those facts go, and a failure must not change it silently.

## Examples

- The local model is stopped. A question about a contract is reported as unavailable, although a hosted provider is configured.
- An operator reviews agent activity and sees durations and outcomes, but no family text.

## Exceptions

None.
