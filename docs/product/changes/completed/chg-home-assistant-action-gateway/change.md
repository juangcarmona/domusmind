---
id: CHG-HOME-ASSISTANT-ACTION-GATEWAY
type: product-change
title: 'Use a Home Assistant action gateway for connected homes'
status: applied
base-revision: '107045c11d8bcfd033b1aa6600aff403f33397b3'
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
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-HOME-ACCESS
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "Responsibility for device access stays in Homes and Operation."
  - id: FR-HOME-READINGS
    cause: BR-HOME-ACCESS
    relationship: derived-from
    digest: sha256:419c7752d5fd89715b2e8d2da6303040fe977962bf2c97edb866ea2f24ce7e21
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "The change extends actions under a separate reviewed scope and preserves reading permissions."
  - id: UC-ASK-ABOUT-THE-HOME
    cause: BR-HOME-ACCESS
    relationship: governed-by
    digest: sha256:28bd4c5ef7012ce4833478d8f3b6b8d114f0565b010dae01cafd03a54ae2fb0e
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "The reading use case and its permissions are preserved."
  - id: SB-HOME-GARAGE-REFUSED-IN-GROUP
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:de505982b0cd85615c733f2c741ec205a8e59a23b4cd716b83bd1e6bd6bc7bff
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "The group refusal for security devices is preserved."
  - id: SB-HOME-LIGHTS-CONFIRMED
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:68b2df0b065422bfcf1a93b4f030db00a16521ef85c573c4ecef8365bd089dcd
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "The existing light action still requires one confirmation."
  - id: SB-HOME-RESULT-UNKNOWN
    cause: BR-HOME-ACCESS
    relationship: illustrates
    digest: sha256:2b6cdcf5d6dc207b52028589e5ef240eb7533757d329aadd6bc1a07fee31d484
    cause-digest: sha256:36d19ef339170ad2f6463deb57f98645c8f3508a26eb5c97eb48d8a069711868
    reason: "Unknown results remain visible and are never retried."
  - id: SB-HOME-GARAGE-REFUSED-IN-GROUP
    cause: UC-CONTROL-HOME-DEVICE
    relationship: illustrates
    digest: sha256:de505982b0cd85615c733f2c741ec205a8e59a23b4cd716b83bd1e6bd6bc7bff
    cause-digest: sha256:d1bb576a20aa34c6f00364436fe34b6e53f7dd79e4b8caff47f3f73ec4b9e6c4
    reason: "The group refusal for security devices is preserved."
  - id: SB-HOME-LIGHTS-CONFIRMED
    cause: UC-CONTROL-HOME-DEVICE
    relationship: illustrates
    digest: sha256:68b2df0b065422bfcf1a93b4f030db00a16521ef85c573c4ecef8365bd089dcd
    cause-digest: sha256:d1bb576a20aa34c6f00364436fe34b6e53f7dd79e4b8caff47f3f73ec4b9e6c4
    reason: "The existing light action still requires one confirmation."
  - id: SB-HOME-RESULT-UNKNOWN
    cause: UC-CONTROL-HOME-DEVICE
    relationship: illustrates
    digest: sha256:2b6cdcf5d6dc207b52028589e5ef240eb7533757d329aadd6bc1a07fee31d484
    cause-digest: sha256:d1bb576a20aa34c6f00364436fe34b6e53f7dd79e4b8caff47f3f73ec4b9e6c4
    reason: "Unknown results remain visible and are never retried."
---

## Problem

The product limits home actions to six verbs. DomusMind can recognize and read a device in Home Assistant while being unable to use actions its integration publishes. A fixed command list requires a DomusMind release for each new action or parameter.

## Intended Product Outcome

For an authorized home, DomusMind uses the connected Home Assistant installation to discover the actions and parameters available for the requested devices. The same confirmation flow works for newly published actions of known scope without a DomusMind release. The product shows the precise home, devices, action and effective parameter values before requesting confirmation.

The member who asked confirms once. DomusMind checks current authority and whether the offer still describes the same effects before sending it. Home Assistant performs the action. The response distinguishes verified state, unknown result and an action that was not sent, for each device.

## Rationale

Home Assistant describes service actions and can return actions applicable to a target. That information supports discovery, but appearance in a catalogue alone does not establish a safe effect or permission. DomusMind owns household permission and confirmation. Home Assistant owns its devices and execution. [Home Assistant WebSocket API](https://developers.home-assistant.io/docs/api/websocket/).

The synthetic Aldeaclara example uses a living-room air conditioner limited to 30 °C and a bedroom air conditioner limited to 28 °C. These are fixture values. The intent asks for 30 °C or each unit's maximum if lower, so the preview states 30 °C and 28 °C before confirmation. A reported setpoint confirms the setting, while room temperature is a separate reading.

## Affected Product Areas

Homes and Operation defines action eligibility, confirmation and outcomes. Telegram and web Chats use the same permission boundary for ordinary devices. The accepted typed-agent and core-authority boundaries support a generic action proposal without granting the model independent execution.

The dwellings draft retains its separate proposals for dwelling records, advance authorization and automation management. The classification draft continues to own the classification workflow.

## Consent Transition
Homes opened under the six-verb disclosure keep their current scope until a manager reviews the broader disclosure. The renewed scope covers direct actions with a verifiable effect on authorized devices. Newly published actions in that scope do not require individual enrollment.

## Open Questions

At implementation review, qualify what the connected Home Assistant versions expose about target-specific constraints and effect scope. Actions with unverifiable effects remain unavailable.

## Product Acceptance

- In the synthetic Aldeaclara case, one confirmation applies the two explicit heat settings and reports the result separately for each unit.
- A newly published action with a new parameter reaches confirmation and executes through the same product version after confirmation.
- An unverifiable effect, an unauthorized target, or a change to the confirmed scope prevents execution. A partial or unknown result is reported without an automatic repeat.

## Out of Scope

Conversation history, edits to Home Assistant configuration or automations, scheduled or unattended actions, and deployment.
