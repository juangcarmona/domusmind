---
id: TERM-TELEGRAM-DELIVERY-OUTCOME
type: domain-term
title: "Group delivery outcome"
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
---
## Definition

The observable state of sending one attributed result to its bound group: pending while eligible work remains, confirmed when Telegram acknowledges acceptance, skipped when policy prevents a send, failed when a definite terminal failure is known, or uncertain when a send may have succeeded but acknowledgement cannot establish the outcome.

## Distinguish From

Confirmed means accepted by Telegram, not read by every person. Uncertain is not a definite failure or an exactly-once guarantee. Content production, transport acceptance and household action execution are separate outcomes.

## Usage

Managers inspect redacted status, timestamps, attempt count and error category with the occurrence or update identity. Status does not require retained message bodies and does not authorize automatic resend after uncertainty.
