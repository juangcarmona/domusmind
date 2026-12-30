---
id: QR-ASSISTANT-PROVIDER-PRIVACY
type: quality-requirement
title: Protect household information sent to assistant providers
status: active
quality-attribute: security
applies-to:
  - UC-CHAT-ASK-ASSISTANT
  - UC-TELEGRAM-ASK
verification:
  - scenario: Assistant context contains no information unavailable to the invoking member.
  - scenario: Members can identify which target handles a request.
  - scenario: A member can inspect provider data-sharing boundaries before using the assistant.
uses-terms:
  - TERM-ASSISTANT-PROVIDER-TARGET
  - TERM-ASSISTANT-RESPONSE
---

## Requirement

Assistant requests MUST include only information the invoking member is authorized to access and only the context needed for the request. Before use, the product MUST explain whether each configured target is hosted or local and what request text and household context it receives. Each response MUST identify the target that handled it. Provider credentials MUST be treated as secrets and MUST NOT be exposed to ordinary household members.

## Measurement

- A member cannot cause provider context to include data outside that member's existing permissions.
- The model in use and the provider that handled a response are visible to household members.
- The product never returns provider credentials.
