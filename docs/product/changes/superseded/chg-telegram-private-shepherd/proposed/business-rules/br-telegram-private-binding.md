---
id: BR-TELEGRAM-PRIVATE-BINDING
type: business-rule
title: Bind a private channel request to current member authority
status: active
applies-to: [BC-CHATS, BC-FAMILY]
uses-terms: [TERM-MEMBER, TERM-TELEGRAM-BOT-IDENTITY]
---

## Rule

A member authenticated in DomusMind must explicitly bind the permitted bot and their numeric Telegram identity to their household access through a short-lived single-use proof. Each eligible invocation must be an original direct request from that account in its paired private chat. The effective scope is the intersection of current member access, channel consent and the approved integration operation. Recheck the binding and disclosure before returning the result. Unlink or disable household access to stop further processing and replies. Keep only the necessary redacted execution and delivery evidence under the approved retention policy.

## Rationale

One-to-one conversation still crosses an external service and does not create access to household data.

## Examples

The invited adult can request one day of Agenda for an explicitly selected child under their active named Shepherd grant. Forwarding the request to a group conveys no channel authority.

## Exceptions

None.
