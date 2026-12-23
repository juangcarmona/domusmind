---
id: BR-FAMILY-ACTION-CONFIRMATION
type: business-rule
title: "A family action needs one confirmation from the member who asked"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-FAMILY-ACTION-POLICY
  - TERM-CURRENT-LIST
---

## Rule

- The product MUST show the exact change before applying it. Only the member who asked may confirm, correct or cancel that offer.
- A confirmation applies to one offer, once, and only before the offer expires. The product checks the member, group audience, policy, permission and target again when it applies the change.
- A batch is applied completely or not at all.
- Missing or ambiguous details, such as the list, the hour or two products with the same name, MUST be asked in the same conversation. The product MUST NOT guess them. A quantity or duration that nobody stated stays unstated.
- The first use in a household needs a manager's consent to the family action policy. A manager who asks may confirm the policy and their displayed change together. Consent to read or publish does not count.
- If a change cannot be applied, nothing changes, the product says why, and the member may ask again. The product never retries it alone. An applied change never runs again.
- The household change and the delivery of its receipt are separate outcomes. An uncertain receipt never repeats the change.

## Rationale

A decision made in the conversation needs the same protection that Inbox review gave: one person decides, on something exact, and the owning area still checks it.

## Examples

- Ana asks for milk and nougat. Luis presses the button; nothing happens and Ana's offer stays open.
- The list was archived after the offer. Ana confirms; nothing is added and she is told why.
- "Tengo ensayo a las 8" could be morning or evening, so the product offers both.

## Exceptions

None. A change applied immediately with a real Undo would need its own Product Change.
