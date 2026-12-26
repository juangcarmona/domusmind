---
id: BR-HOME-ACCESS
type: business-rule
title: "The family can ask about everything at home, and every action is confirmed"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-INTEGRATION-CONNECTION
  - TERM-SECURITY-DEVICE
---

## Rule

**Reading**

- The operator configures the connection. A household manager then opens the home to the family. From that moment every linked member can read its sensors, device states, presence and cameras, in any of the household's conversations, and can use the operations authorized below. DomusMind identifies the dwelling before it reads or acts.
- Before opening it, the manager MUST see what can be read and done, by whom, and that images and answers sent to Telegram are also kept there. Opening the home is the consent for both.
- Settings MUST list the known sensors and devices of each home. A manager can restrict any of them there. A new one appears in the list, but nobody can read or use it until a manager classifies it. DomusMind may suggest what it is.
- A live image requested in conversation is delivered to the person or group that asked. Saved recordings and automated clip delivery follow a separate reviewed recording and delivery policy. It is not sent to a model, and DomusMind does not keep it. The history keeps only that an image was shown.

**Acting**

- An ad hoc action MUST be shown first and confirmed once by the member who asked, unless covered by a current advance authorization under BR-HOME-ADVANCE-AUTHORIZATION. An explicitly armed automation may run only the reviewed event responses its approval covers.
- Every linked member, including children, may ask for actions from any conversation, except on security devices.
- Only adults may act on security devices, and only from Chats in the web app. In Telegram, also in a conversation between adults, the bot refuses and says where to do it.
- A confirmation offer lasts 10 minutes. After that it expires and nothing happens.
- The catalogue shows which actions each capability provides and which are supported and authorized. Support can include temperature settings, recording, scenes and scripts. Composite actions inherit the restrictions of their effects, and unresolved effects block execution.
- The answer says what the device reports after the action. If it does not confirm the change, the product says that the result is unknown and does not repeat the action.

Home Assistant keeps the devices and reports their state. Authorized managers can manage supported automations from DomusMind. See BR-HOME-ADVANCE-AUTHORIZATION for authorization requirements.

## Rationale

The owner decided on 23 December 2026 that asking about the home is trivial and should work by default, and that any device can be used after a confirmation. A door or an alarm needs a signed-in adult, because an unlocked phone would otherwise be enough. A short-lived offer is useful for actions the member requests as needed, and reviewed authorizations make narrowly defined repeated actions possible.

## Examples

- "¿Hay alguien en casa?" is answered in the group.
- Vera, aged ten, asks the bot to turn off the living-room lights. It shows the action, she confirms, and the bot reports that they are off.
- Ana asks the group to open the garage. The bot answers that an adult can do it from Chats.

## Exceptions

None.
