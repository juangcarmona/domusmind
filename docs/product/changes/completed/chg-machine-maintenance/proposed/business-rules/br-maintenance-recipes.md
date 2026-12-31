---
id: BR-MAINTENANCE-RECIPES
type: business-rule
title: "The operator approves a maintenance recipe once and it can then run again"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Rule

- Only the platform operator approves a recipe, for one version, one machine and stated limits. The policy of the machine MUST also allow that version.
- Before the first approval, the operator sees what the recipe would change on that machine now, what it keeps and why.
- After the approval, the operator's own agents may run that version when the operator asks, and on the schedule that the operator approved. Each run needs no new confirmation.
- A change to the recipe, its machine, its limits or its schedule ends the approval. The operator can withdraw it at any time, and withdrawal takes effect before the next run.
- An agent MUST NOT approve, schedule or widen a recipe. It may propose one.
- A recipe keeps anything that is in use, not finished, not saved elsewhere or uncertain, and says so. It never removes the data of a service or a backup.
- A run that would go beyond its limits stops before it changes anything and asks the operator.
- Every run leaves a record that the operator can read: what changed, what was kept and why, and what the machine reports afterwards. The operator is told when a run changed something, failed or has a doubt. A run with nothing to do stays silent. The record is kept for 90 days.
- When an adult stops all agents, scheduled recipes stop too, without asking. A run that has not started does not start. The operator starts them again.
- When the result of a run is not known, the product says so and does not repeat it.

## Rationale

Maintenance that asks every time is not done. A fixed and reviewed procedure can be trusted to run again, because it always does the same thing.

## Examples

- The operator reads the list of what a clean-up would remove, approves it for every night, and reads in the morning that it removed three finished work folders and kept one with changes that were not saved.
- A new version of the recipe also removes old images. It waits for a new approval, and the old version keeps running.

## Exceptions

None.
