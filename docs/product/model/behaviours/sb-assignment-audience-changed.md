---
id: SB-ASSIGNMENT-AUDIENCE-CHANGED
type: structured-behaviour
title: "Audience or requester revocation stops a prepared publication"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A confirmed family-group assignment has prepared a result under its current read scope"
  - "The verified group roster changes or the responsible manager loses authority after that read"
when: "The delivery is attempted"
then:
  - "No part of the prepared result is sent"
  - "The assignment stops and no queued retry can send the result"
  - "A new verified audience and confirmation are required before future group editions"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

Audience or requester revocation stops a prepared publication.

## Boundaries

Check the destination at send time, even if the data was readable earlier in the occurrence.
