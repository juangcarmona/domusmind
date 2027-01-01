---
id: BR-TELEGRAM-DELIVERY
type: business-rule
title: "Delivery retries reuse a result and preserve uncertainty"
status: active
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-DELIVERY-OUTCOME
  - TERM-TELEGRAM-ATTRIBUTION
---
## Rule

A duplicate inbound update or scheduled occurrence MUST NOT repeat inference, proposal capture or domain actions. Concurrent work and restart recovery use the same durable identity. Once a result is produced, transport retry MUST reuse that result and attribution, not run the producer again.

At most three transport retries, in addition to the initial attempt, MAY occur for definitely retryable failures known not to have accepted the send. For a job all attempts MUST stay within 30 minutes of its due instant and outside quiet hours. When the person responsible asks to retry an occurrence that did not run (BR-TELEGRAM-JOB-POLICY, BR-TRIGGER-IS-NOT-PUBLICATION), the 30 minutes count from that request instead. When an occurrence waited for quiet hours to end, they count from that end. For an interactive invocation, use a 30-minute window from receipt. Each attempt rechecks authority and destination. Expiry, revocation or quiet hours stops retries. A publication that quiet hours stopped before any part of it was sent is prepared again when they end (BR-TELEGRAM-JOB-POLICY). An uncertain one is not. Otherwise no stale catch-up occurs unless a person asks for it.

An ambiguous post-send failure MUST become uncertain without automatic resend. A definite exhausted failure becomes failed. A policy-suppressed unsent result becomes skipped. Telegram acceptance becomes confirmed, not proof of human receipt or reading. The outcome and redacted reason MUST remain visible to the household manager within metadata retention. No exactly-once transport guarantee may be claimed. Unknown execution progress after interruption MUST NOT be replayed blindly; absent a safely reusable result, close it as failed or uncertain according to evidence.

## Rationale

Repeating generation or actions on notification failure risks duplication. Honest uncertainty is safer than treating a missing acknowledgement as permission to resend.

## Examples

A definite rate-limit rejection can retry the same result within the window. A connection loss after a possible accepted send records uncertainty and does not resend. Re-delivery of the same bot update cannot produce a second answer. The 09:00 summary did not run because of a power cut. The manager presses Retry at 11:00, and its attempts can continue until 11:30.

## Exceptions

A Plan or routine reminder may be sent once later than 30 minutes, if the activity has not started (BR-REMINDER-DELIVERY). It says that it is late, unless it only waited for quiet hours to end. A message that an adult asked for inside quiet hours is sent then (BR-QUIET-HOURS). Neither is sent again after an uncertain result. Existing provider-routing fallback for the original production attempt remains separately governed; transport retries never restart that attempt.
