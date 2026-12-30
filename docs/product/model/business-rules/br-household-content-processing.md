---
id: BR-HOUSEHOLD-CONTENT-PROCESSING
type: business-rule
title: "Household content is processed only where the household allows"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Rule

- A request from any conversation, with the context it needs, may be sent to a hosted model only when a manager selected that provider and members can see that choice. Otherwise it is processed locally.
- Household documents, their text and questions about them are always processed locally. When a request needs both a document and other information, all of it is processed locally. Earlier messages in a conversation that contain document content are left out of a hosted request, or the request is processed locally.
- Members MUST be able to see which model is in use and whether it is local or hosted.
- The product MUST NOT switch to another provider when the one in use cannot answer. The request is then unavailable.
- Requests, documents, evidence and answers MUST NOT enter agent operating history, telemetry or logs. Conversation history and recent messages are the only places where DomusMind keeps the text of a conversation. A remembered fact is a short statement that members can see and remove (BR-REMEMBERED-FACTS).

## Rationale

Families share private facts. They need to know where those facts go, and a failure must not change it silently.

## Examples

- The local model is stopped. A question about a contract is reported as unavailable, although a hosted provider is configured.
- An operator reviews agent activity and sees durations and outcomes, but no family text.

## Exceptions

None.
