---
id: FR-TELEGRAM-PAIRING
type: functional-requirement
title: "Pair only a verified closed household audience"
status: active
derived-from:
  - UC-TELEGRAM-PAIR-GROUP
  - BR-TELEGRAM-CLOSED-AUDIENCE
verification:
  - scenario: A manager pairs one private group after every human proves their numeric binding through authenticated household access and current full-audience evidence is valid; no job is implicitly enabled.
  - scenario-ref: SB-TELEGRAM-OUTSIDER-PAUSE
  - scenario: A revoked human binding pauses group-data answers and publications until the audience is reconciled.
  - scenario: An unknown member or unexpected second bot prevents activation even when all known human member checks succeed.
  - scenario: Missing complete roster evidence prevents sending; a Telegram member count alone does not satisfy the check.
  - scenario: Group migration or bot removal pauses pending work and requires explicit verified re-pairing rather than automatic destination substitution.
  - scenario: A disabled or removed household person loses invocation and audience eligibility immediately upon current authorization checks.
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-BOT-IDENTITY
---
## Requirement

The product MUST support manager-controlled pairing, pause, reconciliation and revocation of at most one private family group per household. It MUST verify numeric destination, bot and per-person bindings and recheck current authorization and audience before data access or disclosure. Every human recipient MUST be authorized in that same household. Outsiders, unexpected bots, incomplete roster evidence and uncertain audience MUST prevent both interactive data replies and scheduled publications. The product MUST explain Telegram's roster-verification limits honestly and MUST NOT substitute counts or known-member checks for a complete audience assurance. No pairing may manufacture a household Person or broaden an integration grant.

## Rationale

An external group's actual audience is a separate security condition, not a consequence of the requester's household access.
