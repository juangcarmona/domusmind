---
id: BR-NAMED-AGENT-INSTANCES
type: business-rule
title: Address the same named agent within its authorized scope
status: draft
applies-to: [BC-AGENTS, BC-CHATS]
uses-terms: [TERM-AGENT-INSTANCE, TERM-AGENT-TYPE, TERM-FAMILY-AGENT]
---

## Rule

- In Agents, a person with creation authority selects a type, optionally enters a name, and reviews and edits the agent's instructions. The type provides its starting role, instructions and eligible tools. If the name is blank, the instance displays the type name. Saving the agent records its own instructions and identity. Editing its instructions does not edit the type or any other agent of that type.
- Linked members can create private agents under BR-PERSONAL-AGENT-LIMITS. Household managers can create shared instances. Operators manage agent definitions and permissions for operator resources under their existing rules. Several instances can use the same type with different names, instructions or authorized machine and resource scopes.
- A member chooses an eligible instance by name. When the name is ambiguous among instances the member can address, ask which one. A work item, recurring assignment or channel refers to the instance's identity. Renaming it preserves those references. Removing it pauses its assignments until the requester reviews and confirms a replacement.
- A household manager can choose the coordinating family agent used by the existing verified Telegram family group from Agents. When Chats selects that same instance, both channels address the same named agent. Each conversation retains its own audience, history and permission checks.
- An Agenda agent can read and use the Agenda tools available to its type within its live scope. A member can ask an eligible Agenda or coordinating agent what is on today for each person. Any Agenda change requires its existing authorization and confirmation. A recurring briefing only reads and publishes under its confirmed scope.
- Types, names, instructions and deployment locations confer no authority. The core admits each requested specialist for the current requester, audience, capability and target scope. A coordinator receives only what it may include in the result. Operator-only resources and node rights follow their separate explicit grants. A household group cannot receive operator-only observations. Personal agents keep the owner boundary of BR-PERSONAL-AGENT-LIMITS.

## Rationale

People should recognize the agent they chose and be able to use several specialists of one type without merging their identities, histories or permissions.

## Examples

Jeffrey is an Owl available in Chats and is the coordinating agent for the family's verified Telegram group. Atlas is another Owl. An authorized operator can use two Beaver instances with scopes for different machines.

## Exceptions

None.
