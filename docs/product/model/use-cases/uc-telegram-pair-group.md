---
id: UC-TELEGRAM-PAIR-GROUP
type: use-case
title: "Pair and reconcile the closed family group"
status: active
primary-actor: ACT-HOUSEHOLD-MANAGER
supporting-actors:
  - ACT-HOUSEHOLD-MEMBER
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-BOT-IDENTITY
---
## Goal

Authorize one private family group without inventing household members or widening data access.

## Trigger

A manager requests pairing or reconciliation through existing authenticated household access.

## Preconditions

The manager can administer the household. Each human uses their own authorized household access to verify a numeric Telegram identity binding. The destination and bot identities are verifiable.

## Main Flow

1. The manager inspects external disclosure, retention and roster-assurance limitations.
2. Each authorized person proves their own Telegram numeric binding through authenticated household access; no human password is shared with the bot.
3. The manager confirms the full private-group roster and selects the verified numeric group and bot identity.
4. DomusMind checks current membership evidence, every human binding and the explicit integration read/disclosure grants; incomplete evidence prevents activation.
5. The manager explicitly pairs the group. DomusMind shows active or paused state and the reason. No schedule is enabled implicitly.

## Alternative Flows

The manager pauses or revokes the pairing or a grant. A person revokes their own identity binding. A roster or destination change pauses disclosure and requires reconciliation; a new destination requires explicit re-pairing.

## Failure Conditions

An outsider, unexpected bot, incomplete roster, unverifiable binding or insufficient current evidence leaves both replies and publications paused. Telegram's inability to list all members is disclosed, never presented as successful verification.

## Postconditions

Pairing and grant metadata is auditable without credentials or message bodies. Existing household membership and record permissions are unchanged.
