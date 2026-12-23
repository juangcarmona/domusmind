---
id: CHG-TELEGRAM-PRIVATE-SHEPHERD
type: product-change
title: Ask Shepherd privately after linking household access
status: superseded
base-revision: a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7
operations:
  add:
  - UC-TELEGRAM-PRIVATE-ASK
  - BR-TELEGRAM-PRIVATE-BINDING
  - FR-TELEGRAM-PRIVATE-SHEPHERD
  modify: []
  remove: []
unaffected:
- id: BC-CHATS
  cause: BR-TELEGRAM-PRIVATE-BINDING
  relationship: applies-to
  digest: sha256:a25351cc6e43e98d99e98ff7546ea4ce0ff0bc6e8d05a65e77b0c23ac7596f03
  cause-digest: sha256:a1fa7dc29e3d3f1b2032f9726f27ace4a3a1c255ae538a2c7db02aa3310df488
  reason: The binding rule adds a scoped private entry path without changing who owns existing chats or family group
    publication.
- id: BC-FAMILY
  cause: BR-TELEGRAM-PRIVATE-BINDING
  relationship: applies-to
  digest: sha256:1b48c9a4b2eba0dfb34314f7afbe1b5801e4f8c41e0ab5a586a9e7da57f7ee4f
  cause-digest: sha256:a1fa7dc29e3d3f1b2032f9726f27ace4a3a1c255ae538a2c7db02aa3310df488
  reason: Household still owns membership. The private channel uses current household membership and explicit Agenda
    delegation.
---

## Problem

Scheduled Agenda and group replies serve the whole family. A member also wants a private question answered using the reads they have been individually granted.

## Intended Product Outcome

After the family Agenda is verified, an invited member explicitly links a Telegram account to their own authenticated household account. They can ask Shepherd in a private bot conversation and receive an authorized read-only answer. DomusMind owns personal and household grants and the member can revoke the link. The existing group rules govern family Agenda independently.

## Rationale

A one-to-one channel is useful for questions whose answers are not shareable with the group. It needs a distinct audience and explicit consent even when it uses the same family account.

## Affected Product Areas

Member access, channel enrollment and delegated read-only household answers. The pilot uses one invited adult and one day of Agenda for explicitly selected children under the named Shepherd grant already scoped in #387. The Telegram account and private chat need their own signed-in enrollment and disclosure consent. A self-agenda or household-wide read would require an explicit operation decision.

## Open Questions

Confirm the invited adult, selected child scope, household time zone, permitted fields and the minimum Telegram disclosure. Confirm the use of a separately enrolled bot to qualify Herd reception before any decision on the existing group bot.

## Product Acceptance

After #387 demonstrates a real authorized read and a real post-revocation denial, a linked adult receives one bounded answer grounded in current selected-child Agenda. Revocation between read and send discards the prepared output. An unbound person, forwarded message, group invocation of the private flow or revoked binding cannot read it. The member can see who processes the answer and how to withdraw access. Telegram sends no household action directly and the processing path retains no conversation transcript.

## Out of Scope

Persistent history, general file search, attachment and voice ingestion, home-device control, household mutations and automatic Inbox staging. Changes to the group receiver and audience require their own approval. Before approval, add the private pilot exception to CON-PRODUCT-CURRENT-SCOPE after the Documents scope change is resolved. ProductShape rejects concurrent modifications to that global artifact. The existing group reply requirement remains scoped to group text.

The existing [#387](https://github.com/juangcarmona/domusmind/issues/387) owns qualification of the underlying named consent and read. The [candidate Herd contract](../../../../integrations/herd-private-agenda-candidate.md) describes the additional private-channel authority.

## Delivery tracking

<https://github.com/juangcarmona/domusmind/issues/387>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
