---
id: FR-TELEGRAM-IMPORT-DOCUMENT
type: functional-requirement
title: Import one attachment after authenticated confirmation
status: active
derived-from: [UC-TELEGRAM-IMPORT-DOCUMENT]
verification:
  - scenario: "The active member’s confirmed import creates one available revision across duplicate updates and confirmations."
  - scenario: "Revoked linking, an unknown audience, an unbound member or interruption prevents an available document and a group receipt."
---

## Requirement

An explicit original selection in the verified group can initiate a bounded review. Download and ingestion require current member and destination authority and the selecting member’s authenticated confirmation. Only an authorized, fully validated revision is published in Documents. Import status is visible to the authorized reviewer in DomusMind.

## Rationale

The selection and successful transfer are separate facts. The accepted web journey determines when the original and its audience are available.
