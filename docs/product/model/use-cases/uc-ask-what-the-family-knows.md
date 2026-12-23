---
id: UC-ASK-WHAT-THE-FAMILY-KNOWS
type: use-case
title: "Ask about a thing, a person, a contact or the past"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-KNOWLEDGE
governed-by:
  - BR-HOUSEHOLD-CONNECTIONS
  - BR-KNOWLEDGE-CLASSIFICATION
  - BR-SEARCH-ONLY-WITHIN-SCOPE
  - BR-DOCUMENT-ANSWER-EVIDENCE
uses-terms:
  - TERM-HOUSEHOLD-CONTACT
  - TERM-REMEMBERED-FACT
---

## Goal

Get everything that matters about a subject without knowing where it is kept.

## Trigger

A member asks, for example "what do we know about the boiler?"

## Preconditions

The people in the conversation are linked members.

## Main Flow

1. Owl works out the subject.
2. The agents gather what everyone in the conversation may read: records, papers, dates, contacts and remembered facts.
3. Owl answers briefly, most useful first, and says where each fact comes from.
4. The member asks for more. An adult can also correct a wrong connection.

## Alternative Flows

- Two things match: Owl asks which one.
- The member asks when something happened: the answer gives the date and its source.
- A useful contact is not in DomusMind: Owl proposes adding it.

## Failure Conditions

- Nothing is known: Owl says so and invents nothing.
- A source cannot be read: Owl says which part is missing.
- Part of it is private to others: it is left out, without saying that it exists.

## Postconditions

Nothing changed, except a connection that an adult corrected.
