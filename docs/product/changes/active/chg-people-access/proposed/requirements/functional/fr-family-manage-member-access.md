---
id: FR-FAMILY-MANAGE-MEMBER-ACCESS
type: functional-requirement
title: Household access, departure and recovery
status: active
derived-from:
  - UC-FAMILY-LEAVE-HOUSEHOLD
  - UC-FAMILY-RECOVER-ACCESS
  - UC-FAMILY-PROVISION-MEMBER-ACCESS
  - UC-FAMILY-ACCEPT-ACCESS-INVITATION
  - UC-FAMILY-MANAGE-INVITATION
  - UC-FAMILY-DISABLE-MEMBER-ACCESS
  - UC-FAMILY-ENABLE-MEMBER-ACCESS
  - BR-FAMILY-MANAGERS-ADMINISTER
  - BR-FAMILY-MANAGER-KEEPS-OWN-ACCESS
verification:
  - scenario-ref: SB-FAMILY-DEPARTURE-CANCELLED
  - scenario-ref: SB-FAMILY-PROVIDER-RECOVERY
  - scenario-ref: SB-FAMILY-MANAGER-MEDIATION
  - scenario-ref: SB-FAMILY-PERSON-LEAVES
  - scenario-ref: SB-FAMILY-MANAGER-ACCESS-PROTECTED
  - scenario-ref: SB-FAMILY-RECOVERY-INVITATION
  - scenario-ref: SB-FAMILY-SOLE-MANAGER-RECOVERY
  - scenario-ref: SB-FAMILY-RECOVERY-ACCEPTED
  - scenario-ref: SB-FAMILY-MANAGER-PROVISIONS-ACCESS
  - scenario-ref: SB-FAMILY-MANAGER-DISABLES-ACCESS
  - scenario-ref: SB-FAMILY-MANAGER-ENABLES-ACCESS
  - scenario-ref: SB-FAMILY-PET-ACCESS-REJECTED
  - scenario-ref: SB-FAMILY-MANAGER-KEEPS-OWN-ACCESS
  - scenario-ref: SB-FAMILY-INVITATION-OTHER-EMAIL-REJECTED
  - scenario-ref: SB-FAMILY-ACCEPT-ACCESS-INVITATION
  - scenario-ref: SB-FAMILY-REVOKE-ACCESS-INVITATION
  - scenario-ref: SB-FAMILY-REPLACE-ACCESS-INVITATION
uses-terms:
  - TERM-MEMBER-ACCESS
  - TERM-MANAGER
provenance:
  source: openspec/specs/family/spec.md (Member Access Provisioning); docs/_legacy/04_contexts/family-member-management.md (MemberAccessStatus, Permission rules)
  confidence: high
  recovered-from: documentation
---

## Requirement

The product MUST support copyable single-use invitations, replacement and revocation of pending links, and disabling and re-enabling access. It MUST show each person's access as No Access, Invited or Provisioned, Active or Disabled. It MUST enforce BR-FAMILY-MANAGERS-ADMINISTER for every request, MUST reject invitations for pets, and MUST NOT let a manager disable their own access. It MUST leave provider credentials to the provider.

The product MUST support departure and recovery for the existing person as described in UC-FAMILY-LEAVE-HOUSEHOLD and UC-FAMILY-RECOVER-ACCESS. It MUST notify the other adults when a recovery invitation is sent.

## Rationale

A person needs a way to regain access without losing their history.
