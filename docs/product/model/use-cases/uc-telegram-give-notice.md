---
id: UC-TELEGRAM-GIVE-NOTICE
type: use-case
title: "Tell the family something useful without being asked"
status: draft
primary-actor: ACT-TELEGRAM-BOT
supporting-actors:
  - ACT-HOUSEHOLD-MEMBER
bounded-context: BC-CHATS
governed-by:
  - BR-AGENT-INITIATIVE
  - BR-QUIET-HOURS
  - BR-FAMILY-ACTION-CONFIRMATION
  - BR-TELEGRAM-CLOSED-AUDIENCE
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-QUIET-HOURS
---

## Goal

The family learns in time about something nobody asked about.

## Trigger

An agent finds something in the household's information that matters soon, for example an excursion tomorrow with nothing prepared.

## Preconditions

A manager has seen what notices are and has not stopped them. The kind of notice is not silenced.

## Main Flow

1. The agent checks that the whole group may know it, or that it is only the subject and date of a paper in a family folder (BR-DOCUMENT-DATES-PROPOSED), that it was not said before and that it is not quiet hours.
2. The bot publishes a short notice as Owl, and says where the information comes from.
3. If it proposes a change, the notice has Yes and No.
4. An adult, or the member it concerns, presses Yes. The change is applied under the normal rules.

## Alternative Flows

- Someone presses No, or nobody answers: nothing changes and the notice is not repeated.
- An adult silences that kind of notice: the agents stop giving it.
- The daily limit is reached: the notice waits or is dropped if it is no longer useful.

## Failure Conditions

- The information changed before someone pressed Yes: nothing changes and the bot says why.
- The notice would reveal something private: it is not given.

## Postconditions

The family knows, and nothing changed without a person.
