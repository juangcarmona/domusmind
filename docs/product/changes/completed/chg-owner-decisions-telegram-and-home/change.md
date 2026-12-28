---
id: CHG-OWNER-DECISIONS-TELEGRAM-AND-HOME
type: product-change
title: 'Publish work results to the internal chat and Telegram, answer in the household language and fix the home action values'
status: applied
base-revision: '1177819451d55acd840efd8e0d4037729d10fd3a'
operations:
  add: []
  modify:
    - BR-HOME-ACCESS
    - BR-TELEGRAM-CONVERSATIONS
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - FR-HOME-ACTIONS
    - FR-HOME-READINGS
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-HOME-ACCESS
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: BC-CHATS
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5
    reason: "The decision does not change what this artifact says or requires."
  - id: BC-AGENTS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:661cd6146bbd3c5c15005b8f8dcc9a8784b8807b9123b75605be447ee67d4cf5
    reason: "The decision does not change what this artifact says or requires."
  - id: FR-TELEGRAM-CONVERSATIONS
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: derived-from
    digest: sha256:951711429dea5e19ae334836c24c0bace8a36a4e985f309a2d194e1dfc021f05
    cause-digest: sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5
    reason: "The decision does not change what this artifact says or requires."
  - id: FR-WORK-TRIGGERS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: derived-from
    digest: sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52
    cause-digest: sha256:661cd6146bbd3c5c15005b8f8dcc9a8784b8807b9123b75605be447ee67d4cf5
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: BR-HOME-ACCESS
    relationship: governed-by
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-CONTROL-HOME-DEVICE
    cause: BR-HOME-ACCESS
    relationship: governed-by
    digest: sha256:681da9459d7587186568cdf873128f503205e80b8917de3f23ec65654c39d00e
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-TELEGRAM-START-CONVERSATION
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: governed-by
    digest: sha256:0b25e16abbd9815b29eb0dc17951787f3158fab8284420872be13861cf9ef040
    cause-digest: sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5
    reason: "The decision does not change what this artifact says or requires."
  - id: UC-MANAGE-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: governed-by
    digest: sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583
    cause-digest: sha256:661cd6146bbd3c5c15005b8f8dcc9a8784b8807b9123b75605be447ee67d4cf5
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-HOME-GARAGE-REFUSED-IN-GROUP
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:de505982b0cd85615c733f2c741ec205a8e59a23b4cd716b83bd1e6bd6bc7bff
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-HOME-LIGHTS-CONFIRMED
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:68b2df0b065422bfcf1a93b4f030db00a16521ef85c573c4ecef8365bd089dcd
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-HOME-RESULT-UNKNOWN
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:2b6cdcf5d6dc207b52028589e5ef240eb7533757d329aadd6bc1a07fee31d484
    cause-digest: sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513
    reason: "The decision does not change what this artifact says or requires."
  - id: SB-CONVERSATION-STAYS-APART
    cause: BR-TELEGRAM-CONVERSATIONS
    relationship: illustrates
    digest: sha256:2a3c1cede449c53f7e60b83b1eb11d2423395fbb47c5daf627d8df772f45b0f1
    cause-digest: sha256:cc56bf450e1e43e6239b902091e3cf0ade20e9c14f66db0cb279cc594614cce5
    reason: "The decision does not change what this artifact says or requires."
  - id: LC-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: transitions[].governed-by
    digest: sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d
    cause-digest: sha256:661cd6146bbd3c5c15005b8f8dcc9a8784b8807b9123b75605be447ee67d4cf5
    reason: "The decision does not change what this artifact says or requires."
---

## Problem

Three things the epic's build left open had no answer in the model. The documents named no channel for a work trigger's published result, so the build could deliver nothing. Home questions in Telegram matched English phrases only, although the model says the household has a primary language. The Home Assistant action offer lifetime and verb set were implementation defaults, not product values.

## Intended Product Outcome

A work trigger's result that a person chooses to publish goes to the internal chat and to Telegram, to the audience the existing rules allow. The result of an operator-only job goes to the operator in the internal chat, and to the operator's private Telegram chat if one is paired. Telegram answers, home questions included, are understood and given in the household's primary language, not by fixed phrases. An action offer at home lasts 10 minutes, and the actions are turn on, turn off, open, close, lock and unlock.

## Rationale

The owner decided these points on 25 December 2026, answering the gaps left by the epic #442 work:

| Question | Answer | What it changed |
| --- | --- | --- |
| Where are work trigger results published? | Telegram, and also the internal chat (refined by the owner on 25 December 2026) | BR-TRIGGER-IS-NOT-PUBLICATION |
| In which language do Telegram answers work? | The household's, with the request interpreted in the household's primary language rather than by fixed English phrases | BR-TELEGRAM-CONVERSATIONS, FR-HOME-READINGS |
| Do the 10-minute offer lifetime and the verb set stay? | Yes; they become accepted product values | BR-HOME-ACCESS, FR-HOME-ACTIONS |

The recipient is not invented here. It follows from rules already accepted: family publications go to the family group under a manager's explicit job authorization (BR-TELEGRAM-JOB-POLICY), and a personal agent writes only to its owner in private (BR-TELEGRAM-CONVERSATIONS). The same audiences apply in the internal chat. The owner also decided on 25 December 2026 that the result of an operator-only job goes to the operator in the internal chat (the operator's own conversation in Chats) and to the operator's private Telegram chat if one is paired.

## Affected Product Areas

Agents (work triggers), Telegram conversations, and Homes and platform operation (reading and acting at home).

## Open Questions

None. The point left open earlier, where the result of an operator-only job with no family audience goes, was resolved by the owner on 25 December 2026: to the operator in the internal chat, and to the operator's private Telegram chat if one is paired.

## Product Acceptance

- A published work trigger result is delivered in the internal chat and in Telegram, only to the audience the existing rules allow, and in Telegram only to a conversation whose audience is verified at that moment.
- The result of an operator-only job appears in the operator's own conversation in Chats, and in the operator's private Telegram chat if one is paired, and reaches nobody else.
- A home question in the household's primary language, worded without any fixed phrase, is understood and answered in that language.
- An action offer confirmed after 10 minutes does nothing, and no action outside the six verbs is offered.

## Out of Scope

- The architecture decision on the skill verifier model (#449), which is not a product rule.
- Delivery: today the publication sink reports no channel, and home questions match English phrases only. Applying this definition does not change that.
- Channels other than the internal chat and Telegram, other languages beyond the household's primary language, and further home verbs.
