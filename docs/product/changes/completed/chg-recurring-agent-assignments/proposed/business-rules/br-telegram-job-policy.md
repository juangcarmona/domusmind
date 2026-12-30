---
id: BR-TELEGRAM-JOB-POLICY
type: business-rule
title: "Each publication needs explicit scope and local occurrence authority"
status: active
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-JOB-AUTHORIZATION
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-QUIET-HOURS
---
## Rule

Every job requires a household manager's explicit enablement of its producer, read scope, paired group audience, schedule and IANA timezone after disclosure. No timezone may be inferred from the server or invented as a household setting. The initial suggested daily Agenda is 09:00 Europe/Madrid only when explicitly selected. Jobs follow the household's quiet hours (BR-QUIET-HOURS), from 22:00 inclusive through 08:00 exclusive unless a manager changes them.

For a verified group, a manager MAY explicitly consent once to direct reads of the shared household Agenda, shared lists and shopping, and the names and categories of current Household Assets. This covers future eligible shared records and uses the existing whole-audience and source checks. The Agenda schedule can be saved and enabled on the same screen only with explicit scheduling intent. The consent remains valid while the authorizing manager, exact pairing and approved disclosure remain current, subject to revocation. This mode does not require periodic grant expiry. Within it, the manager MAY also allow the assistant to interpret what the group writes to the bot, after seeing which providers process it. That permission does not expire either. The manager can withdraw it at any time, and the rest of the consent stays. When the providers, the group or the authorizing manager change, a manager has to allow it again. Changes that invalidate the verified authority suspend both paths and require reconciliation and renewed consent. Legacy grants retain their recorded expiry and scope.

Scheduled Agenda requires separate explicit scheduling and activation within that authority. Pausing a job removes only its permission to send publications. Revoking this household read authorization blocks both its queries and its publications. A separately issued existing grant stays within its own terms. Job edits and retries preserve the occurrence fence, and enabling a new revision MUST NOT resurrect pending work of an older revision.

An occurrence that falls in quiet hours MUST wait and run once when they end. Its result is produced then, from the information of that moment. If another occurrence of the same job is due by then, only the newer one runs. When quiet hours start before a publication is sent, and it is certain that no part of it was sent, its result is discarded and it waits in the same way. Occurrences more than 30 minutes overdue MUST be skipped without backlog replay; for one that waited, the 30 minutes count from the end of quiet hours. The product MUST tell the manager responsible for the job that it did not run, say why or that the cause is not known, and offer to retry. A retry runs it once, after every check below is made again. It can be asked for until the end of the local day on which the occurrence should have been sent, and is not sent in quiet hours. A folded local schedule slot has one occurrence identity and uses the first corresponding instant; the repeated time cannot start another execution. A nonexistent local time is skipped. A durable occurrence key MUST identify household, job and scheduled local calendar occurrence, surviving retries and restarts. At most one execution per job and household is active. Changing schedule or timezone cannot replay already handled local occurrences.

Authorization and closed-audience checks MUST run before reading/production and immediately before every send or retry. Pause and revocation block queued work and retries. Changes to scope, producer, group, schedule or timezone require renewed explicit enablement and invalidate pending work authorized under old settings. Re-enabling does not replay skipped or stale occurrences.

A job MAY read, produce and send only its approved result. It MUST NOT create, modify or approve Plans, Tasks, Routines, List Items, ownership or other household records. It cannot borrow a human identity.

## Rationale

Local scheduling needs explicit authority and stable identity across daylight-saving changes, downtime and reconfiguration. Publication is not autonomous household execution.

## Examples

A manager explicitly selects daily Agenda at 09:00 Europe/Madrid. A restart at 09:31 skips that day's result. The manager is told and can send it with one retry until the end of that day. A job scheduled at 23:00 is sent at 08:00, when quiet hours end. One due at 21:50 that Telegram rejects until 22:00 is prepared again and sent at 08:00. A job scheduled at a nonexistent spring-forward time is skipped, not moved silently.

## Exceptions

For a recurring agent assignment under BR-RECURRING-AGENT-ASSIGNMENT, the requesting household manager confirms the shown group, scope, agent and schedule in the assignment flow. This is explicit job enablement for future eligible editions within the confirmed scope. Management in Agents and the separate job confirmation do not alter the group's existing pairing, disclosures, read or assistant permissions.
