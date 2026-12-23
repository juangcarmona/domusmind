---
id: UC-CHAT-ASK-ASSISTANT
type: use-case
title: Review retained Chats assistant responses
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-CHATS
governed-by:
  - BR-CHAT-MEMBER-ACCESS
  - BR-CHAT-ASSISTANT-READ-ONLY
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
  - TERM-INBOX-PROPOSAL
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Goal

Review a previous assistant response and its provider provenance.

## Trigger

A member reads a retained conversation through its authenticated archive link.

## Preconditions

The member has current access to the thread.

## Main Flow

1. Open the archived conversation.
2. Identify the assistant message and read its stored content and provider attribution.

## Alternative Flows

New household requests can be made in Telegram. The archive has no web assistant invocation or link to start an Inbox workflow. Any retained internal API use keeps its prior authorization and proposal rules.

## Failure Conditions

Current privacy and thread access rules block disclosure of restricted history.

## Postconditions

Reading the response does not trigger inference, stage a proposal or change household state.
