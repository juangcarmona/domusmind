---
id: CHG-HOME-ASSISTANT-ACTION-GATEWAY
type: product-change
title: 'Use a Home Assistant action gateway for connected homes'
status: proposed
base-revision: '4cfe566a68ecb56e13d6bae252a09b11d4deb021'
operations:
  add:
    - SB-HOME-CLIMATE-BATCH-CONFIRMED
    - SB-HOME-NEW-ACTION-DISCOVERED
    - SB-HOME-OPAQUE-EFFECT-REFUSED
    - SB-HOME-ACTION-SCOPE-CHANGED
    - SB-HOME-ACTION-PARTIAL-RESULT
  modify:
    - BR-HOME-ACCESS
    - FR-HOME-ACTIONS
    - UC-CONTROL-HOME-DEVICE
  remove: []
---

## Problem

The product limits home actions to six verbs. DomusMind can recognize and read a device in Home Assistant while being unable to use actions its integration publishes. A fixed command list requires a DomusMind release for each new action or parameter.

## Intended Product Outcome

For an authorized home, DomusMind uses the connected Home Assistant installation to discover the actions and parameters available for the requested devices. The same confirmation flow works for newly published actions of known scope without a DomusMind release. The product shows the precise home, devices, action and effective parameter values before requesting confirmation.

The member who asked confirms once. DomusMind checks current authority and whether the offer still describes the same effects before sending it. Home Assistant performs the action. The response distinguishes verified state, unknown result and an action that was not sent, for each device.

## Rationale

Home Assistant describes service actions and can return actions applicable to a target. That information supports discovery, but appearance in a catalogue alone does not establish a safe effect or permission. DomusMind owns household permission and confirmation. Home Assistant owns its devices and execution. [Home Assistant WebSocket API](https://developers.home-assistant.io/docs/api/websocket/).

The synthetic Almorox example uses a living-room air conditioner limited to 30 °C and a bedroom air conditioner limited to 28 °C. These are fixture values. The intent asks for 30 °C or each unit's maximum if lower, so the preview states 30 °C and 28 °C before confirmation. A reported setpoint confirms the setting, while room temperature is a separate reading.

## Affected Product Areas

Homes and Operation defines action eligibility, confirmation and outcomes. Telegram and web Chats use the same permission boundary for ordinary devices. The accepted typed-agent and core-authority boundaries support a generic action proposal without granting the model independent execution.

The active `CHG-HOMES-AND-RENTAL-RECORDS` draft also modifies these three artifacts. Reconcile the shared artifacts before applying either overlapping proposal after the other. The classification draft continues to own the classification workflow.

## Open Questions

Approve the following consent transition. Homes opened under the six-verb disclosure keep their current scope until a manager reviews the broader disclosure. The renewed scope covers direct actions with a verifiable effect on authorized devices. Newly published actions in that scope do not require individual enrollment.

At implementation review, qualify what the connected Home Assistant versions expose about target-specific constraints and effect scope. Actions with unverifiable effects remain unavailable.

## Product Acceptance

- In the synthetic Almorox case, one confirmation applies the two explicit heat settings and reports the result separately for each unit.
- A newly published action with a new parameter reaches confirmation and executes through the same product version after confirmation.
- An unverifiable effect, an unauthorized target, or a change to the confirmed scope prevents execution. A partial or unknown result is reported without an automatic repeat.

## Out of Scope

Conversation history, edits to Home Assistant configuration or automations, scheduled or unattended actions, and deployment.
