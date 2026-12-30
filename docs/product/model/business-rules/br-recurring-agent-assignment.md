---
id: BR-RECURRING-AGENT-ASSIGNMENT
type: business-rule
title: Confirm recurring reads and publications within one bounded scope
status: draft
applies-to: [BC-AGENTS, BC-CHATS]
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT, TERM-WORK-TRIGGER, TERM-QUIET-HOURS]
---

## Rule

- An assignment has one requester, one named agent instance chosen by that member under BR-NAMED-AGENT-INSTANCES, an editable instruction written by the member, supported timing, an explicitly selected IANA time zone, an approved set of read sources and one destination. The instruction may include the member's own selection criteria and preferred result format. Each eligible run uses the selected agent’s standing instructions and the assignment’s active saved prompt within the confirmed scope. Editing one does not overwrite the other. The prompt stays separate from scheduling and permission.
- The agent interprets natural-language timing into concrete weekdays and local times and asks about anything material that remains ambiguous. A member can ask for more than one timing rule for the same prompt, or keep those schedules as separate assignments. The preview shows the exact prompt, sources and allowed detail, the concrete schedule and next occurrences, the destination and recipients. A preview runs no scheduled work and sends nothing.
- A linked member may confirm their own assignment to a supported private destination. Only a current household manager may propose and confirm an assignment for the verified Telegram family group. A group can receive an assignment only under the current authority in BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-CLOSED-AUDIENCE. A personal agent addresses only its owner under BR-PERSONAL-AGENT-LIMITS.
- The requester confirms the shown assignment once. This admits future editions within that scope without another per-edition decision. Changing the schedule, time zone, destination, audience, agent, or source scope or detail requires fresh confirmation. The changed version stays disabled until confirmed. A wording edit within the same authorized scope invalidates pending work of the old text and may take effect without another confirmation. Text and model output cannot widen the authorized scope.
- Each occurrence may only use the data and detail the requester and every current recipient are all allowed to read for that destination. The product checks this before reading and immediately before every send or retry. It discards a prepared result whose evidence or disclosure is no longer current. It stops the assignment when the requester loses authority or the verified audience changes. A different audience requires verification and a new confirmation. Nothing is disclosed about inaccessible sources.
- A coordinating agent may ask authorized named specialists for their parts of the recurring result. All child work shares the occurrence, current authority, audience and budget under FR-AGENT-COLLABORATION. The product attributes the contributions and distinguishes an incomplete result from a complete one without exposing restricted data. Operator-only tools and observations stay within operator authority.
- The assignment can read and publish the approved result. It cannot change household records, approve changes, send to a second audience or impersonate the requester. Public web lookups follow BR-WEB-LOOKUP. The public lookup may use only the public subject and any necessary town named by the requester and shown in the approved scope. Household inputs remain outside the lookup. Public results carry a source and the time read.
- Apply BR-TRIGGER-IS-NOT-PUBLICATION for timing, retries and occurrence identity, and BR-TELEGRAM-JOB-POLICY and BR-TELEGRAM-DELIVERY for a family-group send. Each occasion has one logical delivery and repeated attempts cannot duplicate a publication. An ambiguous post-send failure stays uncertain under the existing delivery rule. Quiet hours and the daily limit apply even to authorized retries. The Agenda pilot allows one assignment publication per verified family group per household calendar day. The existing daily Agenda job remains separate.
- A daily Agenda assignment uses BR-AGENDA-ANSWER and the approved group projection of calendar detail. For several people it uses household entries and the permitted per-person representation. The argument that the requester could read a personal calendar in their own private conversation never grants that detail to the group. The delivered answer includes all applicable entries, times and participants under that projection. The product can group and phrase them and add clearly separate humor without making claims about the family. It sends a complete plain list when the model fails or the generated Agenda facts cannot be verified against the authorized entries. A successful read with an empty Agenda counts as a valid daily result.
- If an occurrence cannot be executed or a source is unavailable, the product records the reason when known. The requester receives a private notice under their current access, with an authorized retry when the policy permits one. Unavailable, skipped, paused, empty, sent and uncertain results remain distinct. Quiet hours also apply to notices.
- The requester can see the proposal, schedule, destination, recent outcomes and current status in Agents. Try now produces a private preview within the current authorized source and destination scope. It sends nothing to the group, creates no authorization and consumes no scheduled occurrence. Pause and delete stop pending work. Resume requires the same confirmed scope and current authority. No missed work replays automatically after a pause or revocation.

## Rationale

A recurring request needs durable authority that is specific enough to review before it starts and recheck when it acts. The assignment reuses the established distinction between preview, work, authorized reads and publication.

## Examples

A member tells their chosen agent to check a public conference programme daily and report the sessions that match their two written criteria. The prompt and criteria remain editable in Agents.

A manager asks the family agent for the group Agenda at 08:00 on weekdays and 10:30 at weekends, Europe/Madrid. Both schedules use the same prompt. After confirmation the group receives one summary per eligible day and the manager can inspect each result in Agents.

## Exceptions

Other Telegram conversations require a separate product decision and a working bot in that conversation.
