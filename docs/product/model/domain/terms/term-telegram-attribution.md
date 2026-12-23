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

There is one bot, DomusMind. Its answers start with the name of the agent that produced them, such as Owl or Shepherd, or with DomusMind when no agent took part. Interactive answers identify the requester and effective producer; publications identify the job and producer, not an invented human invocation. When inference is used, identify the effective provider target and fallback. A deterministic producer is labelled as such rather than attributed to a model. Managers can inspect the job's enabling actor in security metadata.
