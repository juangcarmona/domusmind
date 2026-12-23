---
id: UC-CHAT-USE-CONVERSATIONS
type: use-case
title: Read retained household conversations
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-CHATS
governed-by:
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Goal

Read an existing household conversation and its history.

## Trigger

A member opens an authenticated conversation archive link.

## Preconditions

The member retains household access and is eligible for the selected thread.

## Main Flow

1. Open the conversation archive and select an authorized thread.
2. Read the preserved messages and provider attribution.

## Alternative Flows

Routine family conversation takes place in Telegram. The web archive has no message composer or navigation entry.

## Failure Conditions

A member without current thread access cannot read its history.

## Postconditions

Reading a conversation does not modify its participants, messages or audit.
