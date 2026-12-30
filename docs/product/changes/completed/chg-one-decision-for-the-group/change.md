---
id: CHG-ONE-DECISION-FOR-THE-GROUP
type: product-change
title: Let the bot help in the family group with one decision
status: applied
base-revision: '49280250'
operations:
  add:
    - SB-TELEGRAM-ONE-DECISION
  modify:
    - BR-TELEGRAM-JOB-POLICY
    - BR-FAMILY-ACTION-CONFIRMATION
    - TERM-FAMILY-ACTION-POLICY
    - UC-TELEGRAM-CONFIGURE-JOB
    - SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
  remove: []
unaffected:
  - id: BC-CHATS
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: BC-CHATS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:96c52a338a4e85ba77c7c400dc4d2b8cf1b88cd63028f55b9f42938e8ef2949a
    reason: "The protection of the audience and of each send stays. Several consents become one."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:61634e1cf4675d54541c60fbcb19003612b84dd506277dc0b51edfc7cd8b8bbd
    reason: "The daily summary is configured as before. Only the earlier permission is simpler."
  - id: FR-CHAT-ASK-ASSISTANT
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: derived-from
    digest: sha256:ae9ca52b96df7106c86898fa4ef13ee8c735048761946edc61ebcf2329e7bb14
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: derived-from
    digest: sha256:0309ce7bcc8e77918ca0b5b799eb6ea730468c6331251842f480c65d03eef0b2
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:96c52a338a4e85ba77c7c400dc4d2b8cf1b88cd63028f55b9f42938e8ef2949a
    reason: "The protection of the audience and of each send stays. Several consents become one."
  - id: FR-TELEGRAM-PUBLICATION
    cause: UC-TELEGRAM-CONFIGURE-JOB
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:61634e1cf4675d54541c60fbcb19003612b84dd506277dc0b51edfc7cd8b8bbd
    reason: "The daily summary is configured as before. Only the earlier permission is simpler."
  - id: UC-CHAT-ASK-ASSISTANT
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:5f53ac6b40fd33f19a6b63a1e27478e5b46756394a408bc00134639afaa6d151
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: UC-GIVE-STANDING-PERMISSION
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:1b3c80a501219f0a43869fa5a67762856dd9d33037d12ad6f3a49c396704590a
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: UC-TELEGRAM-GIVE-NOTICE
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:9b4d65d1b25f3251fcb7951785090609f663955c1bd2f9d2fec2a5e76b518d13
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:96c52a338a4e85ba77c7c400dc4d2b8cf1b88cd63028f55b9f42938e8ef2949a
    reason: "The protection of the audience and of each send stays. Several consents become one."
  - id: SB-FAMILY-ACTION-EXPIRED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:8b49f448b6b89f2e08aa7b5f74ab0718b25893a2590a8d8468a49df5221b3249
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-ACTION-OTHER-MEMBER
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:54467261da0f94589cf0b6170471dcd54df6cee2939cf5202e8098204928fb61
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-ACTION-OVERLAP
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:fe6caaf2de58fe6d74cee0d2c2622cb6dc8fada515a17b9bf646dbba70f58729
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-ACTION-REPEATED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:ff738a94a2d5cecdf9f23e92cdf27028f60923662dcb9984baf19bab01331ca8
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-SHOPPING-IMMEDIATE
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:5918e4156f78117eee1b908e670791b13fb668ee5ad916a9dd2113c9d89d3316
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-SHOPPING-UNDO
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:9ff8144ddbe1ac2985dddaf5ad62e14b0cdb1436f72d3efe3fe622fd32bd4bc5
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-FAMILY-SHOPPING-UNDO-CHANGED
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: illustrates
    digest: sha256:2f2e5c6bbad343de631e94093b07e914773892fb252ec220ce5eee6b867aecca
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:96c52a338a4e85ba77c7c400dc4d2b8cf1b88cd63028f55b9f42938e8ef2949a
    reason: "The protection of the audience and of each send stays. Several consents become one."
  - id: LC-FAMILY-ACTION-OFFER
    cause: BR-FAMILY-ACTION-CONFIRMATION
    relationship: transitions[].governed-by
    digest: sha256:2bbe072936797fb8d48286ef172efc949360c81049bb7e0624f691e16cfc066e
    cause-digest: sha256:b2224fee8c887f60d63c5e62e07c104b14df79a567728ca925d8ec6ab8da8021
    reason: "What needs confirmation and who confirms stay the same. Only when the manager consents changes."
  - id: FR-TELEGRAM-HOUSEHOLD-ACTIONS
    cause: TERM-FAMILY-ACTION-POLICY
    relationship: uses-terms
    digest: sha256:0309ce7bcc8e77918ca0b5b799eb6ea730468c6331251842f480c65d03eef0b2
    cause-digest: sha256:9b080ddb9d4624fa89ec362adc5c4ab27640616bac0e805fcc41342ad01c677c
    reason: "The policy covers the same changes. It is now given with the decision for the group."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: TERM-FAMILY-ACTION-POLICY
    relationship: uses-terms
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:9b080ddb9d4624fa89ec362adc5c4ab27640616bac0e805fcc41342ad01c677c
    reason: "The policy covers the same changes. It is now given with the decision for the group."
---

## Problem

Telegram asked a manager for a reading permission, another for the assistant, another for changes, and had an older one with an expiry and selected resources. Its owner chose the wrong one twice.

## Intended Product Outcome

One decision lets the bot read what the household shares, understand messages and prepare changes. Another covers the documents.

## Rationale

The owner asked on 30 December 2026 for a simple screen and to remove the temporary permissions. Everybody in the group already sees the answers, and every change is still confirmed by the person who asks.

## Affected Product Areas

Telegram settings and conversations.

## Open Questions

None.

## Product Acceptance

- A manager who has verified the group needs one more step to use the bot.
- Ending the decision stops everything that depended on it.
- Nothing private becomes visible.

## Out of Scope

The daily summary, which will become an assignment of an agent.
