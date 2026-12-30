---
id: CHG-RECURRING-AGENT-ASSIGNMENTS
type: product-change
title: Confirm a recurring agent assignment once
status: proposed
base-revision: '492802506f603ead2915208a693ace34fe1a971d'
operations:
  add:
    - TERM-AGENT-TYPE
    - TERM-AGENT-INSTANCE
    - BR-NAMED-AGENT-INSTANCES
    - FR-NAMED-AGENT-INSTANCES
    - SB-AGENT-CREATE-FROM-TYPE
    - SB-ASSIGNMENT-SAME-ORCHESTRATOR
    - SB-ASSIGNMENT-TWO-SPECIALISTS-OF-ONE-TYPE
    - SB-ASSIGNMENT-DELEGATED-BRIEFING
    - TERM-RECURRING-AGENT-ASSIGNMENT
    - BR-RECURRING-AGENT-ASSIGNMENT
    - UC-MANAGE-RECURRING-AGENT-ASSIGNMENT
    - FR-RECURRING-AGENT-ASSIGNMENTS
    - SB-ASSIGNMENT-USER-PROMPT
    - SB-ASSIGNMENT-WEEKDAY-WEEKEND
    - SB-ASSIGNMENT-SHARED-AGENDA
    - SB-ASSIGNMENT-AGENDA-FALLBACK
    - SB-ASSIGNMENT-AUDIENCE-CHANGED
    - SB-ASSIGNMENT-REVIEW-CHANGED-SCOPE
    - SB-ASSIGNMENT-GROUP-AUTHORITY
    - SB-ASSIGNMENT-QUIET-HOURS
    - SB-ASSIGNMENT-MISSED-RUN
    - SB-ASSIGNMENT-WEB-LOOKUP
    - SB-ASSIGNMENT-TRY-NOW
    - SB-ASSIGNMENT-SOURCE-REVOKED
  modify:
    - TERM-FAMILY-AGENT
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - BR-TELEGRAM-JOB-POLICY
  remove: []
unaffected:
  - id: BC-AGENTS
    cause: BR-RECURRING-AGENT-ASSIGNMENT
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:9c4e96c4d7ef8d04320ba371382295bf0164615ea1de19949e59f65a67a67c15
    reason: "Agents continues to own work and its grants. The assignment has a dedicated requirement and use case."
  - id: BC-CHATS
    cause: BR-RECURRING-AGENT-ASSIGNMENT
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:9c4e96c4d7ef8d04320ba371382295bf0164615ea1de19949e59f65a67a67c15
    reason: "Chats continues to own the current conversation and audience boundaries."
  - id: BC-CHATS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "Chats continues to own the current conversation and audience boundaries."
  - id: BC-AGENTS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:14505252785ac02dd35381ac85f65ddcb3dd4cba540a261f4231ce9c9d904891
    reason: "Agents continues to own work and its grants. The assignment has a dedicated requirement and use case."
  - id: FR-TELEGRAM-PUBLICATION
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: derived-from
    digest: sha256:bc757f6fdf8ffe5ba15a383e654c3740511dd4485b5640fffbf61c9d244fb1e1
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "The existing publication controls and timing continue to apply. Assignments have their own requirement for conversational confirmation and management."
  - id: FR-WORK-TRIGGERS
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: derived-from
    digest: sha256:3c5becd708e018ce126d92bd17ac9b6b3986d99d035ce8ce8660c0df7a67cf52
    cause-digest: sha256:14505252785ac02dd35381ac85f65ddcb3dd4cba540a261f4231ce9c9d904891
    reason: "The operator requirement continues to cover its existing trigger workflow."
  - id: UC-TELEGRAM-CONFIGURE-JOB
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:ae7a7a6a0a869c234d6271513061d652bb01584304e5f3867727f864a6a36ef5
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "The existing job configuration flow stays available under its current rules."
  - id: UC-TELEGRAM-PUBLISH
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: governed-by
    digest: sha256:aa360614e29c6b9dea2fda727e7c1e84fbe0d1266fa115cd0c40e51d85929936
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "The existing scheduler still produces and delivers under the same channel authority."
  - id: UC-MANAGE-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: governed-by
    digest: sha256:399ce276b70612f2fb707d42a58e95cc60763f755e555047ae17139812868583
    cause-digest: sha256:14505252785ac02dd35381ac85f65ddcb3dd4cba540a261f4231ce9c9d904891
    reason: "The operator actor and operator workflow stay in place. Members use the separate assignment use case."
  - id: SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:ebc20f687735dc19df876b88654b8f96bd9ad27afc985d3e0c4e5c38c49261dd
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "The group assistant permission is a separate grant and retains its current lifetime."
  - id: SB-TELEGRAM-DAILY-AGENDA
    cause: BR-TELEGRAM-JOB-POLICY
    relationship: illustrates
    digest: sha256:f985f8adff463c6801b5881dfc527552f58ee4bbd300d0ee74762576608ff96c
    cause-digest: sha256:e47f0951ffeb803cbdea4316864d46c3ae1538096f49a5da36548c180cc5afeb
    reason: "The existing Daily Agenda job and its acceptance case remain independent of the assignment rollout."
  - id: LC-WORK-TRIGGER
    cause: BR-TRIGGER-IS-NOT-PUBLICATION
    relationship: transitions[].governed-by
    digest: sha256:ed9596817a2a9efc410245f7e22e150b6c4c77588c328d925c197f43125fe81d
    cause-digest: sha256:14505252785ac02dd35381ac85f65ddcb3dd4cba540a261f4231ce9c9d904891
    reason: "The trigger lifecycle continues to govern disabled, enabled and paused work independently of publication authority."
  - id: BC-AGENTS
    cause: BR-NAMED-AGENT-INSTANCES
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:2fadef257bf77437fd00488c814ddad113ce450ee6ae459779417886c0b1f4c7
    reason: "Agents already owns agent definitions. The new rule describes how individual agents are configured."
  - id: BC-CHATS
    cause: BR-NAMED-AGENT-INSTANCES
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:2fadef257bf77437fd00488c814ddad113ce450ee6ae459779417886c0b1f4c7
    reason: "The conversation still owns its audience and disclosure checks when it addresses a named agent."
  - id: BR-OWL-SPEAKS
    cause: TERM-FAMILY-AGENT
    relationship: uses-terms
    digest: sha256:674b5628a71081f219fca83bb4d0601807830696c799ece5c85907d5c2982af8
    cause-digest: sha256:de6785e588c5c8d2993ada2c3a6a2ba472384734ba5c09dff0562140482341ca
    reason: "The selected Owl instance remains the coordinating family voice. Its display name identifies it."
  - id: BR-STOPPING-AGENTS
    cause: TERM-FAMILY-AGENT
    relationship: uses-terms
    digest: sha256:18d0c6930bd3177b4c6488d69332ac68e2b78b3fc254520ab245e1c4a22591e8
    cause-digest: sha256:de6785e588c5c8d2993ada2c3a6a2ba472384734ba5c09dff0562140482341ca
    reason: "The existing stopping rules still apply. Naming an agent does not create an alternate to a stopped coordinating instance."
  - id: FR-STOP-AGENTS
    cause: TERM-FAMILY-AGENT
    relationship: uses-terms
    digest: sha256:333d8060212e6c8c06b2dbb482bbfebc85e3b4682f3c9aa47cef895d5f58271e
    cause-digest: sha256:de6785e588c5c8d2993ada2c3a6a2ba472384734ba5c09dff0562140482341ca
    reason: "Existing controls still stop one family agent or all family agents."
  - id: FR-WEB-LOOKUP
    cause: TERM-FAMILY-AGENT
    relationship: uses-terms
    digest: sha256:8bbd5130e5ac3f76b9ff34f22acca3707cc9c5274e3e720962479c87dc0c7bee
    cause-digest: sha256:de6785e588c5c8d2993ada2c3a6a2ba472384734ba5c09dff0562140482341ca
    reason: "A configured family instance uses public lookup under the same authorization and disclosure rules."
  - id: UC-STOP-AGENTS
    cause: TERM-FAMILY-AGENT
    relationship: uses-terms
    digest: sha256:cbba32543ff83110de3f8d9d5473cff99c38a5e9b86b706fb05845f343504b6b
    cause-digest: sha256:de6785e588c5c8d2993ada2c3a6a2ba472384734ba5c09dff0562140482341ca
    reason: "The existing operator and household stopping flows retain their current authority."
---

## Problem

A household member can ask an agent to do something once. They need a way to ask that agent to repeat work using an instruction and criteria the member defines.

## Intended Product Outcome

A member asks an agent of their choice to repeat work in Chats or Telegram. They write the instruction and any criteria in their own words. The agent turns conversational timing and destination into a reviewable proposal and asks for missing details. The member sees and can edit the exact prompt that will run, the schedule, time zone, sources and destination. A single confirmation covers eligible runs under that scope. Agents is where the member manages the assignment and sees its results.

The assignment works for any read-and-report request the selected agent can fulfill with its authorized tools. For example, a member can ask an agent to review a public conference programme each day and flag sessions that meet the member's criteria. Someone else can ask a family agent for their Agenda at 08:00 on weekdays and 10:30 on weekends. Independent timing rules can share the same instruction. If the member leaves the weekend time vague, the agent asks before activation.

A person creates an agent by choosing a type, optionally setting a name, and writing or editing its standing instructions. The type supplies the starting tools and specialization. The effective name defaults to the type name. Jeffrey is one instance of type Owl. Chats and the verified Telegram family group can both reach Jeffrey. Another instance can have its own name, instructions and authorized resources. A person can set up an Agenda agent for management and ask Jeffrey or another eligible agent for a daily briefing covering each person's visible entries.

A recurring assignment is a separate prompt given to an existing agent. Its scheduled runs use that agent's instructions and the assignment prompt. A coordinator can collect contributions from the named specialists available within the same request and combine them into one report.

## Rationale

Herd's individual definitions are a reference for editable instructions, stable identities and a reusable starting definition. In DomusMind, choosing a type supplies the initial tools and instructions, subject to previews and grants. An individual's instructions and a recurring assignment's prompt are edited independently.

The schedule, read scope and destination are independently visible decisions. A person's confirmation can bind all three without asking them to approve each edition again. The existing operator workflow under UC-MANAGE-WORK-TRIGGER and FR-WORK-TRIGGERS covers a different actor and remains available.

An assignment is a confirmed publication requested by a person. Notices initiated by agents keep their own rules under BR-AGENT-INITIATIVE.

The family-group proposal keeps the household manager authority of BR-TELEGRAM-JOB-POLICY. The manager who requested the assignment confirms it. An ordinary linked member can ask for their own private assignment when that destination is supported. A private personal agent stays private under BR-PERSONAL-AGENT-LIMITS.

## Affected Product Areas

- Agents owns the type, instance and display-name distinction, as well as assignment proposals, confirmation and management. [#523](https://github.com/juangcarmona/domusmind/issues/523) supplies the work and outcome context. [#542](https://github.com/juangcarmona/domusmind/issues/542) supplies the separate personal-agent journey and live owner boundary.
- Chats and Telegram enforce source and audience rules at the destination. Calendar defines what a group can see and [#466](https://github.com/juangcarmona/domusmind/issues/466) defines the complete Agenda answer and plain-list fallback.
- Public-source assignments apply BR-WEB-LOOKUP and FR-WEB-LOOKUP. The same flow carries the member's own prompt and criteria. The selected agent needs an authorized tool for any source in the proposal.

- [#387](https://github.com/juangcarmona/domusmind/issues/387) records the need for named agents and explicit grants. [#656](https://github.com/juangcarmona/domusmind/issues/656) governs operator agents and node capabilities. A household assignment does not use authority reserved for operator work. An authorized private operator may receive an operator report under the separate operator rules.

## Open Questions

- Review the proposed manager-only confirmation for the family group and the first-delivery daily limit of one new assignment publication per verified family group per household day.
- Review whether wording edits within the confirmed scope should take effect immediately and whether Try now should remain an owner-only preview. Both are proposed below.
- Other Telegram destinations require their own supported conversation and publication authority. They are a separate delivery.

## Product Acceptance

- Create two agents of the same type from Agents with different instructions. Leave one name blank and see the type name, then give the other a name. The starting tools come from the selected type and each agent keeps its own instructions and authority.
- Give the current Owl a configurable name and use the same configured instance in Chats and the verified Telegram family group. Create a second Owl and distinguish the two by stable identity. Renaming one does not retarget an assignment.
- Run a prompt through the chosen coordinator, collect evidence from two authorized named specialists and return their attributed contributions within one run. A specialist outside the audience's scope contributes no data.
- Ask a selected agent to repeat a custom instruction. Review and edit the stored prompt, confirm it and verify that each eligible run receives the saved prompt, with the chosen agent and authorized scope.
- Ask for the same brief at different times on weekdays and weekends. Review the concrete local times and days before the runner schedules either set.
- For a family Agenda example, send two eligible editions with the permitted per-person detail under one confirmation.
- Show a complete plain list when model output is unavailable or changes Agenda facts. Give the owner a private status when the source or execution is unavailable.
- Require fresh confirmation for material changes. Deduplicate deliveries, defer in quiet hours and stop when the requester loses access or the group audience changes.
- In a public-source example, report only the conference sessions that meet the member's criteria and include source links and observation times. Use the same assignment controls and keep household information out of public requests.

## Out of Scope

Changes to Telegram settings, pairing or read grants, retirement of the current daily Agenda job, other Telegram destinations and household mutations. Provider-specific acquisition is outside this Product Change.
