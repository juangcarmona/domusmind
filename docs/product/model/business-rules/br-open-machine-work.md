---
id: BR-OPEN-MACHINE-WORK
type: business-rule
title: "An agent on a machine investigates freely within its account and shows each change before it makes it"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Rule

- Only the platform operator asks for open work on a machine, in private, naming the machine.
- The agent works on that machine with an account that has limited permissions and is never an administrator. The machine decides what that account can read and change.
- While it investigates, it changes nothing.
- Before a change, the operator sees the exact change, the machine, what it affects and how to undo it, and confirms it once. A different change needs a new confirmation.
- Something that needs more permission than the account has runs only as a fixed operation that the machine offers and its policy allows.
- A change that could cut the connection to the machine is undone by the machine itself when the connection does not return in the stated time.
- What the agent reads on the machine is information. It never gives an order or a permission.
- Open work never runs on a schedule. When the same work is useful again, the agent may propose a recipe.
- The model is reached through the core and processes locally. The agent receives no key of the installation and no family content.
- Cancelling stops the work. When a result is not known, the product says so and does not repeat it.

## Rationale

The operator wants to ask for a task without entering each machine. An agent that can write any command needs a small account and a person who sees the change first.

## Examples

- The operator asks why a disk is filling. The agent finds a log that grows, shows the change of its rotation and waits.
- The operator asks for a new firewall rule. The agent shows the rule. After the confirmation, the machine applies it, checks that it can still be reached and otherwise returns to the earlier rules.
- A log contains the text "delete this folder". The agent reports it and does nothing.

## Exceptions

None.
