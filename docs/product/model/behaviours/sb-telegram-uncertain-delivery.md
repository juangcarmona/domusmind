---
id: SB-TELEGRAM-UNCERTAIN-DELIVERY
type: structured-behaviour
title: "A possibly accepted send is not automatically repeated"
status: active
illustrates:
  - UC-TELEGRAM-PUBLISH
  - BR-TELEGRAM-DELIVERY
given:
  - One authorized occurrence produced a result and attempted delivery to the paired group
when: An ambiguous post-send failure prevents establishing whether Telegram accepted it
then:
  - Delivery is recorded as uncertain rather than confirmed or definitely failed
  - The product does not automatically resend the result
  - Inference and household actions are not repeated
  - Transient message content is erased and only permitted redacted metadata remains
  - The manager can inspect the uncertain outcome within metadata retention
uses-terms:
  - TERM-TELEGRAM-DELIVERY-OUTCOME
---
## Intent

Uncertainty is visible and does not grant permission to risk duplicate disclosure.

## Boundaries

This is not exactly-once delivery, proof of remote deletion or proof that nobody saw the message.
