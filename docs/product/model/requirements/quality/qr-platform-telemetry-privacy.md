---
id: QR-PLATFORM-TELEMETRY-PRIVACY
type: quality-requirement
title: "Operating records contain no family content"
status: draft
quality-attribute: confidentiality
applies-to:
  - UC-INSPECT-PLATFORM-NODES
  - UC-CONTINUE-AGENT-WORK
  - UC-MANAGE-WORK-TRIGGER
verification:
  - scenario: "A family request, a document question and a memory handoff are run with marked synthetic text; no log, metric, trace or agent history contains it."
  - scenario: "One request can be followed across DomusMind, agents and search by its technical identifier."
  - scenario: "A credential or address does not appear in any operating record."
---

## Requirement

Logs, metrics, traces and agent operating history (the technical record of what an agent did, which is not its memory) MUST identify the service, node, release and piece of work, and MUST NOT contain messages, prompts, document text, answers, memory or credentials.

## Measurement

Zero occurrences of marked text in every operating record after the scenarios above. How long operating records are kept belongs to the deployment (D84).
