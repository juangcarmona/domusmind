---
id: BR-MACHINE-CHANGES
type: business-rule
title: "Only the operator's own agents change machines, after a confirmation"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-MAINTENANCE-RECIPE
  - TERM-INTEGRATION-CONNECTION
---

## Rule

- The platform operator's own agents are personal agents of the operator. Nobody else can use them, and they are not family agents.
- Only the operator, and agents the operator allows, observe machines and services. The operator's own agents observe and diagnose them whenever the operator asks, without a confirmation.
- When the operator asks them to change a machine or service, for example to restart a service, they MUST show the change first. The operator confirms it once. No change runs without the operator's request, except an approved maintenance recipe on its approved schedule (BR-MAINTENANCE-RECIPES).
- No other agent changes machines. A request from anyone else to change or inspect a machine is refused.
- Running the platform gives these agents no access to family content. Like any personal agent, they read documents, memory and conversations only as far as the operator may read them as a member. Machine permissions and family permissions are separate and never come from one another.
- When an adult stops all agents, Owl asks whether to stop these too.
- The answer says what the machine reports after the change. If the change is not confirmed, the product says that the result is unknown and does not repeat it.

## Rationale

The owner decided on 23 December 2026 to have operator agents that can act on machines when asked (D78), with the same single confirmation as actions at home.

## Examples

- The operator asks their agent why the documents service is slow. It answers with what it observed, without asking for a confirmation.
- The operator asks it to restart that service. It shows the restart, the operator confirms, and it reports that the service is running again.
- A family member asks Owl to restart a machine. Owl answers that it cannot do that.

## Exceptions

An approved maintenance recipe runs again without a new confirmation (BR-MAINTENANCE-RECIPES). A task in which the agent decides the steps follows BR-OPEN-MACHINE-WORK.
