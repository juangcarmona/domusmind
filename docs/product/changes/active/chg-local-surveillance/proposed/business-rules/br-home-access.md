---
id: BR-HOME-ACCESS
type: business-rule
title: "Home readings, confirmed device actions and manager monitoring settings"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-INTEGRATION-CONNECTION
  - TERM-SECURITY-DEVICE
  - TERM-DWELLING-MONITORING-MODE
---

## Rule

**Reading**

- The operator configures the connection. A household manager then opens the home to the family. From that moment every linked member can read its ordinary sensors, device states, presence and camera snapshots, in any of the household's conversations, and can ask for the actions available under the rules below.
- Before opening it, the manager MUST see what can be read and done, by whom, and that images and answers sent to Telegram are also kept there. Opening the home is the consent for both.
- Settings MUST list the known sensors and devices of each home. A manager can restrict any of them there. A new one appears in the list, but nobody can read or use it until a manager classifies it. DomusMind may suggest what it is.
- A requested camera snapshot is delivered to the person or group that asked. It is not sent to a model, and DomusMind does not keep it. The history keeps only that an image was shown.

**Dwelling monitoring**

- Only a household manager may change monitoring settings, and only through the web app. Verify current authority for every affected dwelling, camera and destination. Conversations, agents and indirect device actions cannot change these settings.
- The manager selects who may watch clips for each dwelling. Check current membership and permission for the requested resource on every read, including status, clip listings and direct playback. A grant for one dwelling confers no access elsewhere, even when a recorder or destination is shared. Ordinary camera image access confers no access to retained clips.
- Pending a decision on child access, exclude children from monitoring status and playback. Keep monitoring controls and protected readings outside ordinary device discovery and conversations.
- Each machine keeps its last applied configuration across restart and loss of contact. An unverified submission cannot establish a changed setting.

**Acting**

- Every ordinary action on a device MUST be shown first and confirmed once by the member who asked. No action is immediate, and no agent, schedule or memory acts without a person's request.
- Every linked member, including children, may ask for actions from any conversation, except on security devices.
- Only adults may perform ordinary actions on security devices, and only from Chats in the web app. In Telegram, also in a conversation between adults, the bot refuses and says where to do it.
- A confirmation offer lasts 10 minutes. After that it expires and nothing happens.
- DomusMind discovers actions and parameters from the connected Home Assistant installation for the requested devices. A newly published action can be used without adding it to a DomusMind command list when its parameters can be validated and its effects stay within the authorized scope.
- Authority covers the connected home, the member, the conversation and every affected device. Resolve compound targets and indirect effects before offering an action. An action with unverifiable scope is refused. When any affected device is a security device, the security-device rule applies to the whole offer.
- An offer states the action, its targets and effective values. One confirmation can cover a group of explicitly shown actions. Recheck permissions, targets and the operation's current constraints before sending. A material change invalidates the offer.
- A previously opened home retains its reviewed action scope until a manager accepts the broader disclosure. A newly published action within a reviewed scope does not require separate enrollment.
- The answer reports the outcome per target. An accepted call does not confirm the resulting state. If there is no evidence of the result, say it is unknown and do not send the action again.

Home Assistant owns the devices, their state and its automations. DomusMind delegates authorized actions to it. Home Assistant configuration and automation definitions stay under Home Assistant control.

## Rationale

The owner decided on 23 December 2026 that asking about the home is trivial and should work by default, and that any device can be used after a confirmation. A door or an alarm needs a signed-in adult, because an unlocked phone would otherwise be enough. On 25 December 2026 the owner accepted the 10-minute lifetime of an offer and a six-action limit. The proposed discovery rule replaces that limit with a verified effect scope.

## Examples

- "¿Hay alguien en casa?" is answered in the group.
- Vera, aged ten, asks the bot to turn off the living-room lights. It shows the action, she confirms, and the bot reports that they are off.
- Ana asks the group to open the garage. The bot answers that an adult can do it from Chats.

## Exceptions

None.
