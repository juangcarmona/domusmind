---
id: CHG-RECURRING-AGENT-ASSIGNMENTS
type: product-change
title: Confirm a recurring agent assignment once
status: proposed
base-revision: '492802506f603ead2915208a693ace34fe1a971d'
operations:
  add:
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
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - BR-TELEGRAM-JOB-POLICY
  remove: []
unaffected:
  - id: BC-AGENTS
    cause: BR-RECURRING-AGENT-ASSIGNMENT
    relationship: applies-to
    digest: sha256:b5e11ce0d85204011e5be0bdb31efb0ab6718be411e1f2fdef1e126581e74cde
    cause-digest: sha256:ae5b48ceca74c5c8087000e53dae2f48dbe702af199b1c94eab56709e23d66de
    reason: "Agents continues to own work and its grants. The assignment has a dedicated requirement and use case."
  - id: BC-CHATS
    cause: BR-RECURRING-AGENT-ASSIGNMENT
    relationship: applies-to
    digest: sha256:564bfd39f233292bad9db8bd1dba94e72d78e70beb619624e4aa101f4b120625
    cause-digest: sha256:ae5b48ceca74c5c8087000e53dae2f48dbe702af199b1c94eab56709e23d66de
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
---

## Problem

A household member can ask an agent to do something once. They need a way to ask that agent to repeat work using an instruction and criteria the member defines.

## Intended Product Outcome

A member asks an agent of their choice to repeat work in Chats or Telegram. They write the instruction and any criteria in their own words. The agent turns conversational timing and destination into a reviewable proposal and asks for missing details. The member sees and can edit the exact prompt that will run, the schedule, time zone, sources and destination. A single confirmation covers eligible runs under that scope. Agents is where the member manages the assignment and sees its results.

The assignment works for any read-and-report request the selected agent can fulfill with its authorized tools. For example, a member can ask an agent to review a public conference programme each day and flag sessions that meet the member's criteria. Someone else can ask a family agent for their Agenda at 08:00 on weekdays and 10:30 on weekends. Independent timing rules can share the same instruction. If the member leaves the weekend time vague, the agent asks before activation.

## Rationale

The schedule, read scope and destination are independently visible decisions. A person's confirmation can bind all three without asking them to approve each edition again. The existing operator workflow under UC-MANAGE-WORK-TRIGGER and FR-WORK-TRIGGERS covers a different actor and remains available.

An assignment is a confirmed publication requested by a person. Notices initiated by agents keep their own rules under BR-AGENT-INITIATIVE.

The family-group proposal keeps the household manager authority of BR-TELEGRAM-JOB-POLICY. The manager who requested the assignment confirms it. An ordinary linked member can ask for their own private assignment when that destination is supported. A private personal agent stays private under BR-PERSONAL-AGENT-LIMITS.

## Affected Product Areas

- Agents owns assignment proposals, confirmation and management. [#523](https://github.com/juangcarmona/domusmind/issues/523) supplies the work and outcome context. [#542](https://github.com/juangcarmona/domusmind/issues/542) supplies the separate personal-agent journey and live owner boundary.
- Chats and Telegram enforce source and audience rules at the destination. Calendar defines what a group can see and [#466](https://github.com/juangcarmona/domusmind/issues/466) defines the complete Agenda answer and plain-list fallback.
- Public-source assignments apply BR-WEB-LOOKUP and FR-WEB-LOOKUP. The same flow carries the member's own prompt and criteria. The selected agent needs an authorized tool for any source in the proposal.

## Open Questions

- Review the proposed manager-only confirmation for the family group and the first-delivery daily limit of one new assignment publication per verified family group per household day.
- Review whether wording edits within the confirmed scope should take effect immediately and whether Try now should remain an owner-only preview. Both are proposed below.
- Other Telegram destinations require their own supported conversation and publication authority. They are a separate delivery.

## Product Acceptance

- Ask a selected agent to repeat a custom instruction. Review and edit the stored prompt, confirm it and verify that each eligible run receives the saved prompt, with the chosen agent and authorized scope.
- Ask for the same brief at different times on weekdays and weekends. Review the concrete local times and days before the runner schedules either set.
- For a family Agenda example, send two eligible editions with the permitted per-person detail under one confirmation.
- Show a complete plain list when model output is unavailable or changes Agenda facts. Give the owner a private status when the source or execution is unavailable.
- Require fresh confirmation for material changes. Deduplicate deliveries, defer in quiet hours and stop when the requester loses access or the group audience changes.
- In a public-source example, report only the conference sessions that meet the member's criteria and include source links and observation times. Use the same assignment controls and keep household information out of public requests.

## Out of Scope

Changes to Telegram settings, pairing or read grants, retirement of the current daily Agenda job, other Telegram destinations and household mutations. Provider-specific acquisition is outside this Product Change.
