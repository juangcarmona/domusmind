---
id: QR-TELEGRAM-PRIVACY
type: quality-requirement
title: "Keep Telegram content transient and external disclosure explicit"
status: active
quality-attribute: confidentiality
applies-to:
  - UC-TELEGRAM-PAIR-GROUP
  - UC-TELEGRAM-ASK
  - UC-TELEGRAM-CONFIGURE-JOB
  - UC-TELEGRAM-PUBLISH
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
verification:
  - scenario-ref: SB-TELEGRAM-ORDINARY-MESSAGE
  - scenario: Completed invocation and reply content is erased immediately after execution completion and never survives the absolute 24-hour receipt limit.
  - scenario: Exhausted and uncertain deliveries retain only redacted metadata and no invocation or generated message body.
  - scenario: Delivery metadata is automatically deleted after 30 days, without enabling old updates or occurrences to be replayed as current work.
  - scenario: Pairing, grant and schedule security audits contain actor, action, time and binding identifiers only and are deleted 90 days after revocation.
  - scenario: Before pairing, invocation use and job enablement, people can inspect what Telegram and each hosted or local producer receive, their retention boundary and Telegram deletion instructions.
  - scenario: Operational logs and retained diagnostics contain no Telegram message bodies, provider context, bot tokens or credentials.
  - scenario: An unapproved audience or private-only source is excluded before any provider context is constructed.
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-TELEGRAM-DELIVERY-OUTCOME
  - TERM-ASSISTANT-PROVIDER-TARGET
---
## Requirement

DomusMind MUST keep no Telegram conversation history. Ordinary messages MUST NOT be ingested, retained or sent to models; transport eligibility filtering is not permission to store them. Only eligible invocation text and authorized context may be processed transiently. Invocation and generated reply content MUST be erased after completion and in all cases no later than 24 hours after receipt. Scheduled result content follows the same completion deletion rule and an absolute 24-hour limit from occurrence receipt for execution. Exhausted or uncertain deliveries retain redacted metadata only. Retained operational records MUST NOT contain content fragments, embeddings, model transcripts, provider context or credentials.

Minimal durable delivery metadata is limited to opaque update/occurrence identifiers, destination binding, status, timestamps, retry count and redacted error category, automatically deleted after 30 days from the update receipt or occurrence due time. Pairing, grant and schedule security audit metadata records actor/action/time and binding identifiers, with no message bodies or credentials, and expires 90 days after revocation of the associated binding or authorization. Active configuration remains only while needed to enforce the enabled binding or grant; content is not part of configuration. An open offer keeps only the change it proposes until it is decided or expires. Undo keeps only what is needed to reverse one change and is removed when it is used or expires. A current-list hint keeps only references to the member and the list, never message text, and is removed when the member loses access. To recognise a reply to an earlier result, the product uses the message identifier in its delivery record, which is deleted after 30 days like the rest of that record. The confirmed change and the member who decided it belong to the area that owns the record.

Replay protection MUST NOT rely on keeping message bodies or extending these metadata lifetimes; expired work is stale and cannot execute again.

Before use, the product MUST disclose group-wide visibility, the data sent to Telegram and each configured hosted/local producer, any independent provider retention and the limits of deletion outside DomusMind. Telegram retains group messages under its own policy. The product MUST provide instructions for deleting messages through Telegram and MUST NOT promise remote deletion or recovery of already disclosed information on revocation. Routing/disclosure changes require renewed informed job enablement before further publications. Provider context MUST be minimized and audience-authorized; effective target and fallback remain visible. Credentials MUST remain secret and MUST NOT enter ordinary member views, issues or logs.

## Measurement

Retention checks at completion, 24 hours, 30 days and 90 days after revocation find zero prohibited content or expired metadata in DomusMind and managed delivery processing. Check ordinary-message rejection before model use, audience authorization before context construction, and redaction on success, failure and uncertainty paths. Review user-visible disclosures before pairing, invocation and job enablement; verify that no deletion claim exceeds control over Telegram or a producer. Delivery metadata deletion does not permit stale occurrence replay. These are acceptance obligations, not claims of performed runtime tests.
