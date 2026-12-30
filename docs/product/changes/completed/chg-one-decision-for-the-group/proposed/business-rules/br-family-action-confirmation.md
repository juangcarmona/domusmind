---
id: BR-FAMILY-ACTION-CONFIRMATION
type: business-rule
title: "A change is applied at once or confirmed once, depending on its consequences"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-FAMILY-ACTION-POLICY
  - TERM-CURRENT-LIST
---

## Rule

**Which changes are immediate**

- These changes are applied at once: creating a shared shopping list, and adding, removing, marking or unmarking products on one. The reply says exactly what changed and offers Undo.
- Every other change is shown first and applied after one confirmation. That includes creating, changing or cancelling a Plan or its reminders, changing quiet hours and, if they are supported later, changing people, access or other settings.
- A new kind of change needs confirmation unless an accepted Product Change says that it is small and can be undone completely.
- A confirmation is one button. For a cancellation, the product asks whether the member is sure, with Yes and No.
- A change whose details come from recent messages is always shown first, also a small one.
- An immediate change MUST offer Undo. While Undo is not available for it, it MUST be confirmed instead.
- The product MUST NOT ask twice for the same decision.

**Asking and deciding**

- Missing or ambiguous details, such as the list, the hour or two products with the same name, MUST be asked in the same conversation. The product MUST NOT guess them or apply an immediate change while one is open. A quantity or duration that nobody stated stays unstated.
- Only the member who asked may confirm, correct, cancel or undo. A proposal that an agent made on its own may be accepted by any adult, or by the member it concerns if that member may make the change. Whoever accepted it can undo it.
- The product checks the member, their access and the target when it applies a change. In the group it also checks the audience and the family action policy. A confirmation applies to one offer, once, before it expires.
- Several items in one request are applied completely or not at all, and undone together.
- In the group, the first use in a household needs a manager's consent to the family action policy. A manager who asks may accept the policy and their own change together. The manager gives it in the same decision that lets the bot read and answer there (BR-TELEGRAM-JOB-POLICY).

**Undo and failures**

- Undo reverses only what that request changed. If someone changed the same item since, the product says so and leaves their change alone.
- If a change or Undo cannot be applied, nothing changes, the product says why, and the member may ask again. The product never retries it alone.
- A repeated message, button press or delivery never applies a change twice. An uncertain receipt never repeats it.

## Rationale

On 23 December 2026 the owner decided that not everything needs confirmation and not everything is automatic. Adding or removing milk is trivial. Cancelling an event or creating a user is not. What can be undone easily needs less ceremony.

## Examples

- Ana writes "añade leche y turrón". Both are added, and the reply offers Undo.
- "Quita la leche" matches two products, so the bot asks which one before it removes anything.
- "Tengo ensayo a las 8" could be morning or evening. The bot offers both, shows the Plan and waits for one confirmation.
- Ana presses Undo after Luis marked the nougat as bought. Nothing is undone, because the request is undone as a whole, and she is told that Luis changed the nougat.

## Exceptions

A standing permission replaces the confirmation for the exact changes that an adult allowed (BR-STANDING-PERMISSION). Any adult can undo those.
