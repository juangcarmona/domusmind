---
id: UC-TELEGRAM-PRIVATE-ASK
type: use-case
title: Ask Shepherd privately about authorized household information
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: [ACT-TELEGRAM-BOT]
bounded-context: BC-CHATS
governed-by: [BR-TELEGRAM-PRIVATE-BINDING]
---

## Goal

Receive one useful answer in a verified private Telegram chat.

## Trigger

A previously linked member submits an explicit original request to the enrolled bot in their private chat.

## Preconditions

The member's access, bot, destination, producer and allowed agenda scope are current. The member has seen and accepted the relevant disclosure.

## Main Flow

1. Resolve the linked member and check the permitted read.
2. Obtain authorized agenda evidence and send the minimized invocation to the approved specialist.
3. Check current delivery authority and return one attributed answer.
4. Erase transient data after completion.

## Alternative Flows

A member can unlink in DomusMind. A request to change a household record receives guidance to authenticate and capture it there.

## Failure Conditions

Unknown or revoked permission, a lost destination binding, insufficient evidence or an unapproved provider fallback prevents a household-data answer. An uncertain send is held for reconciliation.

## Postconditions

The member has an answer or a distinct safe outcome. No household record or durable Telegram conversation was created.
