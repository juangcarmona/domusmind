---
id: TERM-CURRENT-LIST
type: domain-term
title: "Current list"
status: draft
defined-in: BC-CHATS
uses-terms:
  - TERM-LIST
  - TERM-MEMBER
---

## Definition

The shared shopping list that one member last changed or chose in conversation with DomusMind.

## Distinguish From

A permission or a household default. Each member has one current list in the group and a separate one in each private conversation, so a private choice never shows in the group. Access is checked again on every request.

## Usage

The product uses the current list when a request names none. Replying to one of their own earlier shopping results makes that list current again. A list named in the request always wins. Asking about the Agenda does not change it. A failed change does not set it.
