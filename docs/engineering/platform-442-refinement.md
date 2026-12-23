# Platform #442 refinement and delivery agreement

The owner selected one DomusMind product and monorepo. The current task organizes refinement; it does not authorize implementation, product apply, merge, deployment, live-data migration or source-repository archival. GitHub parent/blocker relationships are real tracker relationships, not authenticated Lighthouse worker receipts.

## Installed Lighthouse contract

This repository currently pins Lighthouse SDLC 0.24.1. Its `gates.json` defines `triaged` (choose a route), `ready` (problem understood enough to design), `planned` (solution/evidence ready to implement) and `done` (deterministic and named judgement checks pass). Use the installed package rather than a remembered newer workflow. A confirmed estimate strictly greater than eight requires decomposition under `epic-delivery.md`; this is an estimate boundary, not a count of child issues. The owner explicitly requested this epic; no numeric estimate or native admission receipt is fabricated here.

Current issue-control configuration can automatically continue implementation after refinement. The `future` label therefore keeps implementation paused while allowing investigation/refinement. Do not remove it or add `refine`, `implement` or `ready` labels merely to organize the tracker. Native epic execution requires separately authorized host observations, current head/base evidence and owner decisions. One branch/worktree per coherent change is the target; a monorepo does not authorize a single enormous implementation PR.

## Ready to refine

An item can enter investigation/refinement when it identifies the actor/outcome, source authority, current evidence or an explicit inventory question, bounded scope and expected decision/output. Missing implementation detail is the purpose of that work, not a reason to block it. #443 can start first. #444's draft package is prepared, but its final quality baselines consume the inventory; #445 can inspect alternatives while awaiting accepted inputs.

## Definition of Ready for design

- State one useful outcome, who needs it, its canonical ProductShape scope and the current behavior/evidence.
- Identify inclusion/exclusion, owning modules/contracts, authority and affected artifacts. Resolve product questions that change the outcome; preserve explicit design questions.
- Write observable acceptance examples for success and applicable denial, stale revision, outage, retry or recovery cases. Avoid adjectives such as fast or robust without an observable result.
- Record an acyclic dependency graph, current prerequisites and consequential decisions. Distinguish discovery dependencies from implementation ordering.
- Identify a meaningful evidence plan, including real versus substituted providers/transport. Estimate on the installed scale after inspection and split when required.

## Planned and ready to implement

In addition to the design-ready conditions: applicable product approval/apply and architecture decisions are recorded; the smallest solution and exact change scope are reviewed; required prerequisite results are accepted; supported versions/contracts are verified; checks and actual acceptance evidence are named. State rollout/compatibility, migration and rollback when relevant. A quality threshold must be measured/agreed before claiming it met. Do not treat a draft, a receipt, a label or a closed predecessor as execution authority.

## Acceptance-writing guidance

Use the observable pattern: given actor/current authority and initial state, when one event occurs, then state/result/evidence is inspectable. Keep business behavior separate from the technical test method. Cover only applicable boundaries, with explicit constraints. Examples: a repeated Shopping confirmation changes one list once; a revoked page is withheld before Telegram delivery; an older restore cannot revive retired evidence. A proposed synopsis is not proof of complete OCR/indexing. A configuration snapshot is not a live-service probe.

Each issue must state its outcome, scope, canonical sources, acceptance examples, dependencies/decisions, evidence plan, estimate/refinement status and applicable rollout. Refinement can split the broad workstreams below into smaller native subissues; it must not pretend every workstream is implementation-ready today.

## Next planning sessions

1. Establish #443's source/contract/data/runtime baseline and review the prepared #444 source map and product proposal. Confirm missing facts, unresolved scope and quality measures.
2. Refine #445 into decisions on layout, supported Aspire/polyglot composition, persistence, synchronous/asynchronous cases and operations. Agree measurements before selecting targets or adding a broker.
3. Make the smallest #446/#447 source-import/development-composition slice planned. Preserve the running family flow and separate artifacts, then qualify migration before cutover.
4. Deliver concrete family value through #438/#440/#439 while refining memory, governed skills, files and integrations in their own bounded slices. Node/operational work retains private infra authority. Archival is a verified migration exit, not a prerequisite for the new conversation.

This is an ordered proposal for the next days, not a fabricated duration estimate or delivery commitment.

## Workstream and dependency map

| Phase | Issue | Implementation prerequisites |
| --- | --- | --- |
| 0 · refinement | [#443](https://github.com/juangcarmona/domusmind/issues/443) Inventory the platform baseline and migration inputs | None: bounded discovery/refinement |
| 0 · refinement | [#444](https://github.com/juangcarmona/domusmind/issues/444) Reconcile the integrated platform product definition and the 27 proposals | [#443](https://github.com/juangcarmona/domusmind/issues/443) |
| 0 · refinement | [#445](https://github.com/juangcarmona/domusmind/issues/445) Design platform boundaries, Aspire composition and migration decisions | [#444](https://github.com/juangcarmona/domusmind/issues/444), [#443](https://github.com/juangcarmona/domusmind/issues/443) |
| 1 · foundation | [#446](https://github.com/juangcarmona/domusmind/issues/446) Import Herd and YAKER history with monorepo CI and artifact boundaries | [#445](https://github.com/juangcarmona/domusmind/issues/445), [#444](https://github.com/juangcarmona/domusmind/issues/444) |
| 1 · foundation | [#447](https://github.com/juangcarmona/domusmind/issues/447) Run the polyglot platform through Aspire in development | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · family journeys | [#438](https://github.com/juangcarmona/domusmind/issues/438) Complete cited menu and invitation answers in the platform | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447) |
| 2 · family journeys | [#440](https://github.com/juangcarmona/domusmind/issues/440) Complete low-effort family journeys through Telegram and specialists | [#438](https://github.com/juangcarmona/domusmind/issues/438) |
| 2 · family journeys | [#439](https://github.com/juangcarmona/domusmind/issues/439) Retire Inbox and Chats as everyday product surfaces | [#440](https://github.com/juangcarmona/domusmind/issues/440) |
| 2 · capabilities | [#448](https://github.com/juangcarmona/domusmind/issues/448) Implement living knowledge and restore-safe agent memory | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · capabilities | [#449](https://github.com/juangcarmona/domusmind/issues/449) Govern evolving agent instructions and skills | [#448](https://github.com/juangcarmona/domusmind/issues/448), [#450](https://github.com/juangcarmona/domusmind/issues/450) |
| 2 · capabilities | [#450](https://github.com/juangcarmona/domusmind/issues/450) Coordinate specialist agents under shared platform policy | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447) |
| 2 · capabilities | [#451](https://github.com/juangcarmona/domusmind/issues/451) Integrate Telegram and multiple Home Assistant instances through bounded contracts | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · capabilities | [#248](https://github.com/juangcarmona/domusmind/issues/248) Define platform file access and qualify the Nextcloud storage boundary | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · capabilities | [#452](https://github.com/juangcarmona/domusmind/issues/452) Manage bounded triggers, schedules and publication outcomes | [#450](https://github.com/juangcarmona/domusmind/issues/450), [#451](https://github.com/juangcarmona/domusmind/issues/451) |
| 2 · operations | [#453](https://github.com/juangcarmona/domusmind/issues/453) Map real nodes and govern network and node capabilities | [#443](https://github.com/juangcarmona/domusmind/issues/443), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · operations | [#454](https://github.com/juangcarmona/domusmind/issues/454) Qualify platform observability, local inference and recovery | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447) |
| 3 · promotion | [#455](https://github.com/juangcarmona/domusmind/issues/455) Verify migration cutover, rollback and retirement of source repositories | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447), [#454](https://github.com/juangcarmona/domusmind/issues/454) |
| 3 · delivery qualification | [#456](https://github.com/juangcarmona/domusmind/issues/456) Qualify intent-governed unattended delivery and incremental local deployments | [#444](https://github.com/juangcarmona/domusmind/issues/444), [#445](https://github.com/juangcarmona/domusmind/issues/445), [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447), [#454](https://github.com/juangcarmona/domusmind/issues/454) |

## Authority and reuse

Start a new conversation from #442 and this agreement, then select one ready bounded item. ProductShape owns the integrated definition; ArcShape owns architecture; infra.homelab owns private host/deployment inventory and secrets. The old Herd/Yaker code and proposal commits remain available until import. Research and Lighthouse/Lighthouse Control Center retain separate powers; a shared product does not inherit their credentials or activate workers.


## Product intent and architecture as execution sources

#444 owns the what through ProductShape: actors, journeys/capabilities, domain semantics, data/lifecycles, rules/authorization and observable quality intent. #445 owns the how through ArcShape: context/containers/sequences, logical versus physical boundaries, contracts, alternatives/ADRs, persistence, integrations and operating consequences. Both require semantic review and traceability; structural validators alone do not define a correct product or architecture.

The accepted baseline requires the applicable human product review, explicitly authorized apply/materialization, checked merge and architecture decisions. Generated views/citations use their owning CLIs. Resolve conflicts between current code, earlier definitions and new owner intent before unattended admission; code is evidence of current behavior, not automatic normative intent.

#456 qualifies the later delivery loop. Every admitted run binds current product IDs/digests, applicable accepted decisions, issue scope, source/base, permissions and operating bounds. Derived OpenSpec delivery plans, code and tests consume these sources. A change to intent goes back through Product Change review; significant design evolution goes through its ADR/architecture path. Changed inputs invalidate the old admission rather than silently widening it.

Under an explicitly accepted standing policy, supported eligible implementation/review/integration/local-promotion steps can be automatic. Current Lighthouse and hosting gates remain until that qualification exists. Each small local increment must retain artifact identity, actual checks, health/journey evidence and its admitted rollback/recovery. Failed checks, ambiguous external effects, denial or stale context cannot be bypassed to manufacture a deployment. Automatic local promotion, production promotion and source-repository archival remain distinct effects.

Demonstrate one low-risk path and its negative/recovery cases before calling it unattended. Configuration, a green schema check or an agent saying it finished is not evidence that the actual effect occurred.
