---
id: BR-TELEGRAM-CLOSED-AUDIENCE
type: business-rule
title: "Household information goes only to the verified closed family group"
status: active
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-BOT-IDENTITY
  - TERM-MEMBER
---
## Rule

A household manager MUST explicitly pair the household, verified numeric group destination and bot integration identity. Initially there is at most one paired group per household, and a group cannot serve multiple households. Each human recipient MUST be individually bound through existing authenticated household access to a currently authorized person of that household. Numeric identities, not display names or usernames alone, establish bindings. A person may revoke their binding; a manager may pause or revoke pairing and integration grants.

Before each interactive read, production and send, the product MUST check the destination, bot grant and current audience. Interactive invocation additionally requires a currently bound human sender with access to the requested operation. Anonymous, forwarded, unbound and other-bot messages cannot invoke household capabilities. Every disclosed datum MUST be within the integration's explicit read scope and allowed for disclosure to every current recipient; interactive results must also respect the invoker's permissions. Private reads alone never grant group disclosure.

A manager-confirmed full roster, verified bindings and current destination/member checks are required. The bot is the only allowed nonhuman group participant in this initial scope. Any outsider, unexpected bot, unknown member, lost membership-change evidence, removed bot, uncertain audience, destination migration or revoked/disabled household access MUST pause household-data answers and publications until manager reconciliation and valid current evidence. A changed destination needs explicit pairing again; pending work never follows an unverified redirect.

Telegram does not provide complete arbitrary roster enumeration through its Bot API. A member count or successful checks of known people alone MUST NOT be represented as proof of the complete audience. If complete current audience assurance cannot be established with the available evidence, sending remains paused.

An opted-in receiver MUST recover after an ordinary process restart or household power/network outage without another manager verification, regardless of outage duration, when fresh checks establish the same currently authorized closed audience. Preserve the existing human attestation and scope; reacquire sole stream ownership, drain retained membership updates, check the exact bot and private destination, every attested numeric identity/current household access and bot administration, and require the expected member count with continuous current-epoch polling. Duration alone does not revoke consent. Telegram may discard events during a long outage, so this is fresh assurance of current recipients, not proof of uninterrupted historical membership. No household disclosure is admitted while recovery is pending.

Transient transport failures leave authority dormant and retry without a human; repeated receiver replacement can resume the same pending recovery. Human pauses, revoked bindings/grants, changed recipients or destination and competing consumers cannot be restored by technical recovery. Only a legacy pause explicitly caused by receiver restart may rebind the immediately preceding still-active authority after successful current checks; generations never decrease and no permission scope expands. A schedule paused by the old technical invalidation may resume with its occurrence fence intact; a manager-paused schedule never resumes. Interrupted results, stale commands and previously handled occurrences never replay.

## Rationale

A closed group is a disclosure boundary distinct from a requester's private access. Integration identity never replaces household authorization.

## Examples

An authorized person's personal calendar entry stays private even when they mention the bot. An outsider joining a previously valid group pauses both answers and scheduled summaries. A child-agenda-only grant refuses Tasks and Lists reads until separately expanded through accepted product/grant authority.

## Exceptions

None. A non-sensitive explanation of unavailability may be shown without household data; it cannot expose private roster details.
