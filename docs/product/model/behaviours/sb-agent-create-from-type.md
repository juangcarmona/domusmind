---
id: SB-AGENT-CREATE-FROM-TYPE
type: structured-behaviour
title: Create agents of the same type with independent instructions
status: draft
illustrates: [UC-CREATE-PERSONAL-AGENT, BR-NAMED-AGENT-INSTANCES]
given:
  - A linked member in Agents can create personal agents from an available Agenda type
  - The type supplies default instructions and its starting set of Agenda tools
  - The member leaves the first name blank and writes instructions for an Agenda coordination agent
  - The member names the second agent and writes instructions to prepare a per-person daily briefing
when: The member saves the agents and opens their definitions
then:
  - The first agent displays the type name and the second displays the supplied name
  - The agents have different identities and each keeps its own saved instructions
  - Each shows the tools provided by its type subject to the current grant
  - Editing one agent does not change the other's instructions or give either agent new authority
uses-terms: [TERM-AGENT-INSTANCE, TERM-AGENT-TYPE]
---

## Intent

The member can configure agents with the same starting capabilities to do different work.

## Boundaries

Any Agenda mutation still requires the ordinary controls. A recurring briefing has read and publication scope only.
