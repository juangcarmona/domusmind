---
id: TERM-TELEGRAM-ATTRIBUTION
type: domain-term
title: "Group result attribution"
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-MEMBER
  - TERM-ASSISTANT-PROVIDER-TARGET
---
## Definition

The visible distinction between the verified person requesting an interactive answer, the manager authorizing a scheduled job, the producer generating its result and the bot delivering it.

## Distinguish From

The producer is not a household Person. Bot delivery is not evidence that a person requested, approved or read a household action.

## Usage

There is one bot, DomusMind. Its answers start with Owl, who speaks for all the family agents, or with DomusMind when no agent took part. A personal agent signs with its own name in its owner's private conversations. Owl names the agents that worked on an answer when someone asks, and the web app shows them. Interactive answers identify the requester; publications identify the job and producer, not an invented human invocation. When inference is used, identify the effective provider target and fallback. A deterministic producer is labelled as such rather than attributed to a model. Managers can inspect the job's enabling actor in security metadata.
