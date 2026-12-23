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

## State of the refinement

Updated on 23 December 2026. These are refinement assessments against the definitions above. They are not Lighthouse receipts, and the `future` label stays on every issue. No item has an estimate yet, so none meets the Definition of Ready for design.

| Issue | State | What is missing |
| --- | --- | --- |
| #443 | Inventory [published](platform-443-baseline.md) | Owner review. Its open facts are assigned to the issues that need them |
| #444 | Two of four Product Changes applied, two drafted, with [their impact explained](../product/changes/completed/chg-platform-consolidation/impact-review.md) | D1 to D25 are decided and written into the changes. The [agents, memory and skills draft](../product/changes/active/chg-platform-agents-and-operations/change.md) records D50 to D74 and waits for the owner's review. [Homes and platform operation](../product/changes/active/chg-homes-and-platform-operation/change.md) is a separate draft and still needs its conversation |
| #445 | Ready to refine: [decision brief](platform-445-decision-brief.md) | An estimate and a split. Decisions that depend on product text also wait for its acceptance |
| #446 | Not ready | Licences, preserved branches, a history scan for secrets, layout and history decisions (A1, A2) |
| #447 | Not ready | The Aspire 17 experiment and A3 |
| #438, #440 | Partly implemented on `main`; not ready to continue | For #440, the first change is applied; next come the [slices](#next-increment). #438 needs a new outcome after the Nextcloud decisions |
| Others | Not ready | #445 and their own refinement |

## Next increment

**1. Preserve work that exists on one disk.** It comes first because a disk failure or a clean-up would lose it, and it depends on no product decision. It belongs to #443 as migration input.

- Outcome: the [local branches and files](platform-443-baseline.md#work-that-exists-on-one-disk-only) have a second copy.
- Acceptance: each listed commit can be read back from a remote or a verified archive, and the owner has decided to keep or discard each uncommitted file.
- Evidence: commit IDs and checksums read from the second copy.
- Rollback: delete the copy. Nothing running is touched.
- Dependencies: none. Risk: a pushed branch in a public repository is public, so each one is checked first.
- Readiness: **ready to refine.** It is a small, single step. It needs the owner's authorization to publish or archive the branches.

**2. Complete the backup set.** This is separate because it changes production. It belongs to #454 and is specified in the private repository.

- Outcome: every authoritative record in the [data table](platform-443-baseline.md#data-ownership-and-recovery) has a scheduled copy on another machine.
- Acceptance: in an isolated restore, a removed source stays removed.
- Readiness: **ready to refine.** It needs an estimate, a plan and the owner's authorization for a production change.

**3. Approve and apply the first Product Change.** Done on 23 December 2026 in [#463](https://github.com/juangcarmona/domusmind/pull/463). The owner moved its two [conditions](../product/changes/completed/chg-platform-consolidation/change.md#before-applying) to #439.

- Result: the definition is ahead of the code. [Section 11](../architecture/11-risks-and-technical-debt/README.md#accepted-behaviour-that-is-not-built) and the drift markers in `openspec/specs/` list what is not built.

**4. Run the four #445 experiments** in throwaway copies and record the results as ADR evidence.

- Readiness: **ready to refine.** Each needs an estimate and a short plan.

**5. First things the family uses.** The owner confirmed this order on 23 December 2026, on the current repositories and without waiting for the import (E6). All of it is in the family group.

**Paused.** On 23 December 2026 the owner asked to finish the whole definition, then the architecture, then the import, before any feature is programmed. The order below applies after that.

| Order | Slice | Provisional estimate |
| --- | --- | --- |
| 1 | [#458](https://github.com/juangcarmona/domusmind/issues/458) What is on today and any day | 8, [planned](../delivery/plans/issue-458-what-is-on-today.md) |
| 1b | [#466](https://github.com/juangcarmona/domusmind/issues/466) The day told by an agent, with a look ahead, after #458 | 8 |
| 2 | [#459](https://github.com/juangcarmona/domusmind/issues/459) Create Plans for anyone | 8 |
| 3 | [#460](https://github.com/juangcarmona/domusmind/issues/460) Move and cancel Plans, after #459 | 5 |
| 4 | [#461](https://github.com/juangcarmona/domusmind/issues/461) Shopping at once, with Undo | 8 |
| 5 | [#462](https://github.com/juangcarmona/domusmind/issues/462) Reminders and quiet hours | 8 |

Separate conversations, notices, documents and the home follow in that order.

- Dependency of all five: the first Product Change approved and applied.
- Changes in what Herd understands need paired pull requests in both repositories until the import.
- Existing data: the only installation can be reset, and no way back is needed. The reset itself is confirmed when it is about to happen.
- Readiness: **ready to refine.** Each issue has its outcome, current behaviour, acceptance and rollback. The estimates are provisional, and a technical plan is missing.

The documents change follows; its decisions (D8 to D10) are made. The agents change comes next, with D12, D14, D15 and D50 to D74 made. The homes and operation change comes last, with D11, D13 and D16 made. Import, deployment and archival keep their own approvals.

## Workstream and dependency map

| Phase | Issue | Implementation prerequisites |
| --- | --- | --- |
| 0 · refinement | [#443](https://github.com/juangcarmona/domusmind/issues/443) Inventory the platform baseline and migration inputs | None: bounded discovery/refinement |
| 0 · refinement | [#444](https://github.com/juangcarmona/domusmind/issues/444) Reconcile the integrated platform product definition and the 27 proposals | [#443](https://github.com/juangcarmona/domusmind/issues/443) |
| 0 · refinement | [#445](https://github.com/juangcarmona/domusmind/issues/445) Design platform boundaries, Aspire composition and migration decisions | [#444](https://github.com/juangcarmona/domusmind/issues/444), [#443](https://github.com/juangcarmona/domusmind/issues/443) |
| 1 · foundation | [#446](https://github.com/juangcarmona/domusmind/issues/446) Import Herd and YAKER history with monorepo CI and artifact boundaries | [#445](https://github.com/juangcarmona/domusmind/issues/445), [#444](https://github.com/juangcarmona/domusmind/issues/444) |
| 1 · foundation | [#447](https://github.com/juangcarmona/domusmind/issues/447) Run the polyglot platform through Aspire in development | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#445](https://github.com/juangcarmona/domusmind/issues/445) |
| 2 · family journeys | [#438](https://github.com/juangcarmona/domusmind/issues/438) Complete cited menu and invitation answers in the platform | [#446](https://github.com/juangcarmona/domusmind/issues/446), [#447](https://github.com/juangcarmona/domusmind/issues/447) |
| 2 · family journeys | [#440](https://github.com/juangcarmona/domusmind/issues/440) Complete low-effort family journeys through Telegram and specialists | None from the import (E6); the first Product Change applied |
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

The owner decided on 23 December 2026 that Inbox disappears and Chats becomes private conversations with the agents (D2). [#439](https://github.com/juangcarmona/domusmind/issues/439) therefore needs a new title and scope before it is refined.

## Authority and reuse

Start a new conversation from #442 and this agreement, then select one ready bounded item. ProductShape owns the integrated definition; ArcShape owns architecture; infra.homelab owns private host/deployment inventory and secrets. The old Herd/Yaker code and proposal commits remain available until import. Research and Lighthouse/Lighthouse Control Center retain separate powers; a shared product does not inherit their credentials or activate workers.


## Product intent and architecture as execution sources

#444 owns the what through ProductShape: actors, journeys/capabilities, domain semantics, data/lifecycles, rules/authorization and observable quality intent. #445 owns the how through ArcShape: context/containers/sequences, logical versus physical boundaries, contracts, alternatives/ADRs, persistence, integrations and operating consequences. Both require semantic review and traceability; structural validators alone do not define a correct product or architecture.

The accepted baseline requires the applicable human product review, explicitly authorized apply/materialization, checked merge and architecture decisions. Generated views/citations use their owning CLIs. Resolve conflicts between current code, earlier definitions and new owner intent before unattended admission; code is evidence of current behavior, not automatic normative intent.

#456 qualifies the later delivery loop. Every admitted run binds current product IDs/digests, applicable accepted decisions, issue scope, source/base, permissions and operating bounds. Derived OpenSpec delivery plans, code and tests consume these sources. A change to intent goes back through Product Change review; significant design evolution goes through its ADR/architecture path. Changed inputs invalidate the old admission rather than silently widening it.

Under an explicitly accepted standing policy, supported eligible implementation/review/integration/local-promotion steps can be automatic. Current Lighthouse and hosting gates remain until that qualification exists. Each small local increment must retain artifact identity, actual checks, health/journey evidence and its admitted rollback/recovery. Failed checks, ambiguous external effects, denial or stale context cannot be bypassed to manufacture a deployment. Automatic local promotion, production promotion and source-repository archival remain distinct effects.

Demonstrate one low-risk path and its negative/recovery cases before calling it unattended. Configuration, a green schema check or an agent saying it finished is not evidence that the actual effect occurred.
