---
id: FR-WEB-ADMINISTRATION-SURFACE
type: functional-requirement
title: "Administration as the operator's control post"
status: active
derived-from:
  - UC-WEB-ADMINISTER-INSTALLATION
verification:
  - scenario-ref: SB-WEB-ADMINISTRATION-OVERVIEW
  - scenario-ref: SB-WEB-ADMINISTRATION-OPERATOR-ONLY
uses-terms:
  - TERM-WORK-TRIGGER
  - TERM-AGENT-SKILL
  - TERM-INTEGRATION-CONNECTION
---

## Requirement

The product MUST offer Administration, in the account menu of the platform operator only, with these sections in this order:

| Section | What the operator does there |
|---|---|
| **Overview** | Sees what waits for their decision and what needs attention, each with a link to its place |
| **Machines** | Sees each observed machine, asks Suricata, requests a diagnosis, and prepares, reviews and applies changes |
| **Automations** | Creates, enables, pauses and runs triggers; reads their runs; publishes a draft; retries a run |
| **Agent changes** | Reviews a proposed version of an agent's skill, activates it or returns to the earlier one |
| **Connections** | Adds, checks, enables and disables the connections of the installation |

- What waits for a decision is a prepared change that is not applied, a proposed skill version and a draft that is not published. What needs attention is a run that did not happen, a connection that is not verified and a machine whose state is unknown.
- The overview MUST NOT decide or act. The action belongs to its section, with the confirmation that its own rule asks for.
- Each of these functions MUST appear only here. Chats is where people talk with the agents; Administration is where the operator decides how they work.
- Administration MUST NOT show household content that the operator could not read as a member.
- An operator who is not a member of a household MUST be able to open Administration, except for what needs a household.
- A section or function that does not exist yet MUST NOT be shown empty.

## Rationale

Running the installation is work, not only configuration, so it does not fit in Settings. These functions were spread over Settings, Agents and addresses under Chats, one of them twice, and most people saw sections that they could not use.
