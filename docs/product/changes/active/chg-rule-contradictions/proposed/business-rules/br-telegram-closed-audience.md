---
id: BR-TELEGRAM-CLOSED-AUDIENCE
type: business-rule
title: "Household information goes only to people the product knows"
status: active
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-BOT-IDENTITY
  - TERM-MEMBER
---
## Rule

A household manager MUST explicitly pair the household, verified numeric group destination and bot integration identity. There is at most one family group per household, and a group cannot serve multiple households. The household's other Telegram conversations follow BR-TELEGRAM-CONVERSATIONS, with the same checks on every person. Each human recipient MUST be individually bound through existing authenticated household access to a currently authorized person of that household. Numeric identities, not display names or usernames alone, establish bindings. A person may revoke their binding; a manager may pause or revoke pairing and integration grants.

Before each interactive read, household change, production and send, the product MUST check the destination, bot grant and current audience. Interactive invocation additionally requires a currently bound human sender with access to the requested operation. Anonymous, forwarded, unbound and other-bot messages cannot invoke household capabilities. If an accepted Household Documents rule allows it, a bound sender may decide to save a file they sent, in the way that rule defines. The file alone authorizes nothing. Every disclosed datum MUST be within the integration's explicit read scope and allowed for disclosure to every current recipient; interactive results must also respect the invoker's permissions. Private reads alone never grant group disclosure. There are two exceptions. When a member asks about their own day, their personal calendars are included as BR-CALENDAR-SHARED-EXTERNAL-ENTRIES says. A notice may give the subject and the date of a paper in a family folder that only some members can open, as BR-DOCUMENT-DATES-PROPOSED says.

A manager-confirmed full roster, verified bindings and current destination/member checks are required. The bot is the only allowed nonhuman group participant in this initial scope. Any outsider, unexpected bot, unknown member, lost membership-change evidence, removed bot, uncertain audience, destination migration or revoked/disabled household access MUST pause household-data answers, household changes, reminders, notices and publications in that conversation. The family group resumes after manager reconciliation and valid current evidence, except for the technical recovery below. Any other conversation resumes when every person in it is known again. A changed destination needs explicit pairing again; pending work never follows an unverified redirect.

Telegram does not provide complete arbitrary roster enumeration through its Bot API. A member count or successful checks of known people alone MUST NOT be represented as proof of the complete audience. If complete current audience assurance cannot be established with the available evidence, sending remains paused.

After a process restart or a power or network outage of any duration, the product MUST resume without another manager verification when fresh checks establish the same authorized closed audience. Those checks cover sole ownership of the message stream, pending membership changes, the exact bot, its role in the group and the private group itself, every bound identity with its current household access, and the expected number of members. No household data is disclosed and no change is applied while recovery is pending. Telegram may discard events during a long outage, so recovery proves who is present now, not who was present throughout.

Technical recovery MUST NOT undo a person's pause or revocation, accept changed recipients or a changed destination, or widen any permission. Interrupted answers and handled occurrences are not replayed, and offers that were open before the outage can no longer be confirmed.

## Rationale

A closed group is a disclosure boundary distinct from a requester's private access. Integration identity never replaces household authorization.

## Examples

A person's private list stays private even when they mention the bot. When somebody else asks, a personal calendar entry is shown only as busy time. An outsider joining a previously valid group pauses both answers and scheduled summaries. After a six-hour power cut with the same family in the group, the bot answers again without setup. A child-agenda-only grant refuses Tasks and Lists reads until separately expanded through accepted product/grant authority.

## Exceptions

None. A non-sensitive explanation of unavailability may be shown without household data; it cannot expose private roster details.
