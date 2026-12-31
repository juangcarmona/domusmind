# Platform baseline and migration inputs (#443)

This is the inventory that [#444](https://github.com/juangcarmona/domusmind/issues/444) and [#445](https://github.com/juangcarmona/domusmind/issues/445) consume. It records what existed on 23 December 2026. It makes no product or architecture decision, and nothing was changed on any running service to produce it.

Host names, addresses, household data and security findings are kept in the private infrastructure repository. This document only says that they exist where that matters for a decision.

## How to read the labels

| Label | Meaning |
| --- | --- |
| Defined | Written in configuration or documentation |
| Implemented | Code on the default branch |
| Tested | A passing run was seen, or a dated receipt records it |
| Observed | Seen running by read-only inspection on 23 December, 09:43 to 09:50 UTC |
| Proposed | Draft, unmerged branch or idea |
| Unknown | Not established; listed in [Unknowns](#unknowns) |

Code and configuration never count as proof of deployment.

## Source revisions

| | DomusMind | Herd | YAKER | Private infrastructure |
| --- | --- | --- | --- | --- |
| Repository ID | 1176806574 | 1491140602 | 1501678148 | 1121582538 |
| Visibility | Public | Public | Public | Private |
| `main` | `120f779911d938e8dad292ef1e68b3168349ee78` | `2d2868d383b692dfa4b99de2aa45ffb48a0047a8` | `18d6c6c5c6cca15678c305b91ddb420124fcaa8c` | `ae3b2bb96ba07a41a8b6a29ee8ef84310757409e` |
| Commits | 583 | 187 | 85 | 85 |
| Tags | 42 | 0 | 0 | 0 |
| Licence | MIT | **None** | **None**, stated in its README | None |
| Accepted product artifacts | 709 | 102 | 16 | None accepted |
| Active draft Product Changes on `main` | 1 | 5 | 2 | See the source map |

Herd and YAKER are public but unlicensed. On 23 December 2026 the owner decided that they become parts of DomusMind under its MIT licence. YAKER also carries artwork used by permission, recorded only in prose in its `docs/design/yaker.md`; that permission needs checking for the new location. Commit authors are the owner and automation; no outside human contributor appears.

## Implemented versus running

| Subsystem | Running revision | Difference from `main` |
| --- | --- | --- |
| DomusMind: API, web and the only Telegram receiver, in one process | `55340a7e` | Documentation and agent instructions only |
| Herd family backend: intent, document answers, synopsis, Owl context | `3121d597` | Behind by 26 files (Herd #77 and #78) |
| Herd agent pack: eight agents under Aspire | `463c0187` | One test file |
| YAKER family search | `63d5e951` | One workflow and one test |
| YAKER research instance | Unknown; the image has no revision label | Unknown |

Also observed: an identity provider (Keycloak), a local chat model, a local embedding model, LiteLLM, Grafana, Prometheus, Loki, Tempo, Home Assistant, and a separate synthetic candidate with its own data.

### Nodes

| Kind | State on 23 December |
| --- | --- |
| Fixed home nodes, including one with the GPU | Three, all observed |
| Server at the public edge | One, observed; it runs no application |
| VPN | Documented; state of its peers unknown |
| Routers | Documented; not inspected |
| Laptops and other satellites | Documented; not observed |
| Phones | Unknown |

The intended topology is kept in the private infrastructure repository, which has some entries that differ from what was observed. The private record lists them.

Not observed anywhere: Nextcloud, and any message broker for the platform. The existing MQTT broker serves home automation only.

## Components and reuse

| Component | State | Reuse for the platform |
| --- | --- | --- |
| DomusMind domain, application, API and web | Implemented, tested | As is |
| DomusMind Telegram receiver, publication jobs | Implemented, tested, observed | As is; it is the only interactive receiver |
| DomusMind documents, access ledger | Implemented, tested, observed | As is; the storage provider stays open in #248 |
| DomusMind clients for Herd and YAKER | Implemented, tested | Adapt: contracts are duplicated by hand |
| DomusMind Aspire AppHost | Implemented | Adapt: it does not include Herd or YAKER |
| DomusMind asset obligations (`lighthouse/epic-235`) | Proposed; implemented off `main` | Adapt: its migration predates `main`'s December migrations |
| Herd contracts, core, control plane, agent host | Implemented, tested, observed | Adapt the packaging; state is local JSON and SQLite |
| Herd AppHost | Implemented, observed | Adapt or replace: host-specific and on another Aspire major |
| Herd operator console | Implemented, tested | Adapt: separate plain JavaScript UI |
| Herd Telegram pairing and polling | Implemented | Superseded by the DomusMind receiver for the shared bot |
| Herd missions, collectors, Rust node observer | Implemented, tested | Depends on the node decisions in #453 |
| YAKER engine | Implemented, tested, observed | As is; pin its toolchain |
| YAKER memory candidate | Proposed | Adapt; see [Memory candidate](#memory-candidate) |
| Lighthouse, OpenSpec and skill files in each repository | Implemented | Superseded by one root set |

Herd's specialists, intent and document answers, and YAKER's restricted search and retirement, are merged and tested while their Product Changes are still drafts and their ADRs Proposed. That code is evidence of behaviour. It does not approve the intent.

## Version conflicts

| Dependency | DomusMind | Herd | YAKER |
| --- | --- | --- | --- |
| .NET | `net10.0`, SDK not pinned | `net10.0`, SDK 10.0.115 | None |
| Aspire | 13.6.1 | 17.0.0, different project style | None |
| Microsoft Agent Framework | None | 1.28.0; one preview package, only in Suricata | None |
| MCP SDK | 2.2.0 | 2.2.0 | None |
| Rust | None | Edition 2021, 1.91.1 | Edition 2024, floating stable |
| PostgreSQL | 17 without pgvector in Compose | SQLite and JSON | 17 with pgvector |
| Node.js in CI | 24 | 22 | 22 or later |
| ProductShape | 0.26.0 installed, 0.26.1 declared | 0.26.1 | 0.26.1 |
| Lighthouse SDLC | 0.24.1 | 0.34.0 | 0.34.1 |

Microsoft supports [only the latest Aspire release](https://aspire.dev/support/). Support for 13.6, which DomusMind uses, ended on 18 November 2026.

Herd's .NET suites are console programs, so `dotnet test` would find nothing in them.

## Contracts between subsystems

| Contract | Direction | Versioning | Gap |
| --- | --- | --- | --- |
| `herd-documents/1`, `herd-owl-context/1`, `herd-family-intent/0.1` | DomusMind calls Herd over mutual TLS | Protocol string | Identical fixtures copied in both repositories; types written by hand |
| `herd-family-intent/0.2` | Same | Protocol string | **The two repositories hold different fixtures** |
| `herd-family/1`, `herd-document-synopsis/1` | Same | Protocol string | No shared fixture found |
| YAKER `/v1` HTTP API | DomusMind calls YAKER with service tokens | Path, plus a withdrawal-semantics header | YAKER generates OpenAPI; DomusMind's client is hand-written and its fixture differs |
| DomusMind MCP | Herd and external clients call DomusMind | Tool names | Herd mirrors the shapes by hand |
| Domain events | Inside DomusMind only | None | None cross a repository |

No subsystem shares a database with another. No CI job runs the three together.

## Data ownership and recovery

| Data | Owner | Kind | Recovery state |
| --- | --- | --- | --- |
| Household records, document metadata, grants, Telegram checkpoints and delivery fences | DomusMind database | Authoritative | Daily encrypted off-host backup, last success 23 December. Isolated restore tested 22 December with no documents in the archive |
| Original files | DomusMind private volume | Authoritative | Same backup |
| Deletion and access ledger | DomusMind, outside the database | Authority that must outlive a database restore | Same backup. On the synthetic candidate, an older archive plus the newest ledger kept a later restriction and a later deletion |
| Text copies, passages, vectors, index state | YAKER database | Derived; rebuildable from originals | Not part of the daily backup |
| Withdrawal and retirement journal | YAKER, outside its database | Authority that must outlive a database restore | **Needs work before migration**; see the private record |
| Family conversation context | Herd family backend | Expiring hints without household authority | Daily encrypted off-host backup; synthetic restore only |
| Agent runs, receipts, catalog, mission state | Herd pack | Operational | Needs work before migration |
| Accounts and credentials | Identity provider | Authoritative | Daily encrypted off-host backup. Isolated restore tested 16 December |
| Agent memory | None in production | Proposed | The candidate can revive withdrawn entries after an older restore |
| Host inventory and secrets | Private infrastructure and its hosts | Authoritative | Private |

Two facts matter for product and migration:

- **The access ledger is written when readers change, group search is revoked or a document is deleted. No write happens when a document arrives through Telegram.** The current code has no such call ([`WriteDocument.cs`](../../src/backend/DomusMind.Application/Features/Documents/WriteDocument.cs), [`DeleteDocument.cs`](../../src/backend/DomusMind.Application/Features/Documents/DeleteDocument.cs)). The restore guarantee therefore covers later restrictions and deletions. It does not record the initial sharing decision.
- **A permanent retirement cannot be rolled back to an older YAKER binary.** Older binaries refuse to start on the new journal format, by design.

### Unplanned power loss on 22 December

No supervised cold-boot drill has been run, but home nodes lost power that day. Supporting services were unavailable for between about 1 h 45 min and almost 12 h, and three of four needed manual work. Some have been corrected since, and no later reboot has tested that. DomusMind itself stayed available for 99.7% of the period measured. The private record has the detail for each service.

## Identity and inference

- People sign in through the household identity provider. Herd and YAKER authenticate DomusMind with separate service identities.
- Herd calls the local chat model directly, without LiteLLM. YAKER embeddings use LiteLLM and a local model.
- All four logged calls through LiteLLM to the local chat model failed. That route is also the last step of its fallback chain. No successful commercial-provider call is recorded.
- DomusMind's assistant also supports hosted providers, outside LiteLLM. Whether household content may leave the home is therefore a live product question for #444.

## Measured baselines

Small samples; service telemetry starts on 20 December. These are observations, not targets.

| Measure | Value | Source |
| --- | --- | --- |
| Availability over about 46 h, including the power loss | DomusMind 99.7%; supporting services between 73.8% and 96.1% | Probes, 21 to 23 December |
| Weekly grid API | p50 20 ms, p95 108 ms, 19 requests | Telemetry, 48 h |
| Restricted search | Mean 13 ms, 31 requests, nearly empty index | Telemetry, 48 h |
| Embedding through the gateway | p50 76 ms, p95 166 ms, about 11,700 requests | Telemetry, 3 days |
| Herd pack model call, full run | Mean 2.0 s (45 calls), 4.4 s (34 runs) | Telemetry, 3 days |
| Synopsis of a two-page scan, synthetic | 4.5 s and 5.4 s | Release receipt, 22 December |
| Retrieval, correct passage in the top five, identifiers | Text 0 to 10 of 10 and semantic 5 to 8 of 10, depending on passage size | YAKER evaluations, 20 and 21 December, current embedding model |
| Retrieval, correct passage in the top five, paraphrases | Text 0 to 3 of 10, semantic 0 to 5 of 10 | Same |
| Telegram receiver takes over after a restart | 54 s and 64 s | Backup receipt, 23 December |

The retrieval set is English technical documentation and the owner has not reviewed its labels. **Nobody has measured** Telegram answer time in real use, retrieval on Spanish or household documents, restore time in production, or recovery time for a whole host.

## Work that exists on one disk only

Each branch below had no copy on any remote. On 23 December 2026, after the owner agreed, the five in public repositories were pushed unchanged to their own repositories under the same name. None was merged. The private infrastructure branch is still on one disk only.

| Repository | Branch and tip | Content |
| --- | --- | --- |
| YAKER | `codex/family-document-readiness` `6991e54` | Extraction ADR, document-ingestion contract, scanned-calendar OCR fixture |
| Herd | `codex/dolphin-skill-improvement` `f50bb79` | Memory-exchange rehearsal; one YAKER memory test needs it |
| Herd | `codex/private-shepherd-agenda-contract` `629f50f` | Agenda authorization changes and tests |
| Herd | `docs/household-agent-journeys` `d77c2cf` | Agent journeys and C4 proposal |
| DomusMind | `research/keycloak-security-impact-20261215` `995fcbd4` | Identity and isolation assessments |
| Private infrastructure | One operations branch | Listed privately |

Uncommitted files with no other copy: the asset-paperwork and asset-document-discovery drafts, the [#371](https://github.com/juangcarmona/domusmind/issues/371) interface audit, a Herd telemetry plan, YAKER's development and production Compose files, and YAKER's evaluation corpus. These files were not rechecked and still have no other copy.

The two worktrees with uncommitted edits were checked on 23 December 2026. Apart from deleting retired agent-toolkit files:

- **Calendar subscriptions:** one changed line in `docs/README.md`. Nothing worth keeping.
- **`mcp-product-server`:** dynamic MCP client registration (`/oauth/register`), authorization-server metadata, deployment notes and tests, which `main` does not have. The rest builds on an old #233 branch and applies an MCP product change that `main` marks superseded. The owner chose to keep it: it is pushed unmerged as `archive/mcp-client-registration-wip`, and the worktree was left as it was.

These remote branches hold the only published copy of cited or useful content, because their pull requests were closed without merging:

| Branch | Why it must stay |
| --- | --- |
| Herd `codex/claude-product-proposals-20261223` (`3017033e`) | Nine source proposals |
| YAKER `docs/8-family-product-proposals` (`813de324`) | Four source proposals |
| Private infrastructure `codex/claude-product-proposals-20261223` (`066ed8ab`) | One source proposal |
| YAKER `codex/memory-spaces` (`9ad2bdb0`) | Memory candidate |
| Herd `codex/private-shepherd-agenda-pilot`, `codex/telegram-integration-design` | ADR 014 and the pilot test |
| DomusMind `lighthouse/epic-235` | Asset obligations |

## Import constraints

- No submodules, no LFS and no large files. History can be imported.
- Full paths collide: 104 between DomusMind and Herd, 72 between DomusMind and YAKER, 145 between Herd and YAKER. Each import needs its own directory.
- Accepted product IDs do not collide. Their meanings have not been compared here.
- ADR numbers overlap across repositories, and DomusMind uses 0014 twice. YAKER's branch and `main` each have a different ADR-0003.
- Rewriting commit IDs breaks references. YAKER's CI fetches predecessor `a1a46d2b` from its own origin to prove journal compatibility, and DomusMind's integration documents pin Herd and YAKER commits.
- Herd ADR 001 and YAKER's `CON-INDEPENDENCE` declare independent products. Both need explicit supersession.
- The private infrastructure repository is private. Its history must never be merged into the public repository.
- A pattern search over all references in the four repositories found no real-looking credentials. A dedicated history scan is still required before import.

## Cutover and rollback constraints

1. Production runs locally built images pinned by ID. It does not use the registry release flow in [`devops.md`](../devops.md).
2. Backup tooling pins the source revision and image. Each release, including the first from the monorepo, needs a matching update.
3. Some running services read configuration or code from repository checkouts and worktrees. Moving or switching those checkouts changes production. Give them release-owned paths first.
4. The Herd pack's service definition is spread over many overrides, and the YAKER production database has no reproducible definition.
5. Family and research search are not fully separate deployments.
6. Preserve consumer and audience names, client identities, certificate enrolment, telemetry service names, ledger identity and the Telegram stream position.

Hypothesis, not a finding: the small data volume permits a short stop-and-restore cutover. The risk lies in the ledger, the journal, Telegram ownership and recorded consents.

## CI state

| Repository | `main` on 23 December | Gaps |
| --- | --- | --- |
| DomusMind | Backend, web, public site, CodeQL, docs and product checks pass | The Engineering site's browser journey fails with a 10-minute timeout; it last passed on `main` at `a3a7b300`. Product and docs checks are not required |
| Herd | Verification passes | No published image |
| YAKER | Engine passes, 57 tests | `main` is unprotected; no published image |

## Memory candidate

YAKER #10 (`9ad2bdb0555237bd1280eb677f72d96baa49f324`) was closed without merging. It implements private spaces, revisions, snapshots and handoffs to one recipient, for synthetic data only.

- Both of its database tests are marked `#[ignore]`, and the only CI run on that commit is a Markdown check. No passing run of the code was found.
- Its migrations 0002 and 0003 collide with different migrations on YAKER's `main`.
- Expiry and withdrawal hide rows. Restoring an older database can revive them, which contradicts the restore requirement in #448.

## Destination of open work

The [issue map](../product/changes/completed/chg-platform-consolidation/issue-map.md) routes the 20 source issues chosen at consolidation. It missed the open issues below. These destinations are proposals; no issue was closed or moved.

| Source issue | Proposed destination |
| --- | --- |
| [Herd #5](https://github.com/juangcarmona/herd/issues/5) bounded Council, [#14](https://github.com/juangcarmona/herd/issues/14) investigation handoff, [#62](https://github.com/juangcarmona/herd/issues/62) visible failures, [#64](https://github.com/juangcarmona/herd/issues/64) response timeline | [#450](https://github.com/juangcarmona/domusmind/issues/450) |
| [Herd #7](https://github.com/juangcarmona/herd/issues/7) supervised software factory | [#456](https://github.com/juangcarmona/domusmind/issues/456) |
| [Herd #42](https://github.com/juangcarmona/herd/issues/42) node gateways, [#53](https://github.com/juangcarmona/herd/issues/53) node continuity, [#54](https://github.com/juangcarmona/herd/issues/54) edge enrolment | [#453](https://github.com/juangcarmona/domusmind/issues/453) |
| [Herd #57](https://github.com/juangcarmona/herd/issues/57) shared telemetry, [#63](https://github.com/juangcarmona/herd/issues/63) deployed revision evidence | [#454](https://github.com/juangcarmona/domusmind/issues/454) |
| [Herd #66](https://github.com/juangcarmona/herd/issues/66) private Agenda read, [#70](https://github.com/juangcarmona/herd/issues/70) home status audience | [#451](https://github.com/juangcarmona/domusmind/issues/451) |
| [Herd #68](https://github.com/juangcarmona/herd/issues/68) birthdays through Telegram | [#440](https://github.com/juangcarmona/domusmind/issues/440) |
| [Herd #69](https://github.com/juangcarmona/herd/issues/69) public talks | [#452](https://github.com/juangcarmona/domusmind/issues/452) |
| [YAKER #1](https://github.com/juangcarmona/yaker/issues/1) standalone scaffolding | [#446](https://github.com/juangcarmona/domusmind/issues/446), superseded as a standalone product |
| Private infrastructure #11 and #12, shared identity | Stay in the private repository; inputs to [#445](https://github.com/juangcarmona/domusmind/issues/445) |

Open pull requests and DomusMind's own work:

| Item | Destination |
| --- | --- |
| [#246](https://github.com/juangcarmona/domusmind/pull/246) documents, [#247](https://github.com/juangcarmona/domusmind/issues/247), [#249](https://github.com/juangcarmona/domusmind/issues/249) to [#255](https://github.com/juangcarmona/domusmind/issues/255) | [#248](https://github.com/juangcarmona/domusmind/issues/248) and [#438](https://github.com/juangcarmona/domusmind/issues/438); compare with the superseded documents proposal first |
| [#257](https://github.com/juangcarmona/domusmind/pull/257) finances, [#256](https://github.com/juangcarmona/domusmind/issues/256), [#258](https://github.com/juangcarmona/domusmind/issues/258) to [#266](https://github.com/juangcarmona/domusmind/issues/266) | Outside this change; finance stays excluded |
| [#274](https://github.com/juangcarmona/domusmind/pull/274), [#233](https://github.com/juangcarmona/domusmind/issues/233), [#234](https://github.com/juangcarmona/domusmind/issues/234) MCP clients | [#451](https://github.com/juangcarmona/domusmind/issues/451) through #224 |
| [#318](https://github.com/juangcarmona/domusmind/pull/318), [#366](https://github.com/juangcarmona/domusmind/pull/366), [#382](https://github.com/juangcarmona/domusmind/pull/382) delivery tooling | [#456](https://github.com/juangcarmona/domusmind/issues/456) |
| [#368](https://github.com/juangcarmona/domusmind/pull/368), [#370](https://github.com/juangcarmona/domusmind/pull/370) and assets [#235](https://github.com/juangcarmona/domusmind/issues/235), [#359](https://github.com/juangcarmona/domusmind/issues/359) to [#363](https://github.com/juangcarmona/domusmind/issues/363) | Household work under #235; merge or re-base the epic branch before import reorganises paths |
| [#204](https://github.com/juangcarmona/domusmind/issues/204) web assistant, [#343](https://github.com/juangcarmona/domusmind/issues/343) Inbox recovery | Review under [#439](https://github.com/juangcarmona/domusmind/issues/439) before more work |
| [#281](https://github.com/juangcarmona/domusmind/issues/281) OIDC, [#329](https://github.com/juangcarmona/domusmind/issues/329), [#342](https://github.com/juangcarmona/domusmind/issues/342), [#346](https://github.com/juangcarmona/domusmind/issues/346) to [#350](https://github.com/juangcarmona/domusmind/issues/350), [#354](https://github.com/juangcarmona/domusmind/issues/354), [#371](https://github.com/juangcarmona/domusmind/issues/371), [#415](https://github.com/juangcarmona/domusmind/issues/415) | Remain DomusMind work, unaffected by the import |
| Dependabot pull requests and automated worker reports | Ordinary maintenance |
| Private infrastructure #10 | Stays private; input to [#454](https://github.com/juangcarmona/domusmind/issues/454) |

## Unknowns

| Unknown | Needed by |
| --- | --- |
| Terms of YAKER's artwork in its new location; the licence is decided (MIT) | #446, before import |
| Whether DomusMind's Aspire integrations and installation bundle work on Aspire 17, the only supported version | #445 |
| Whether the memory candidate passes its tests | #448 |
| Cause of the failing browser journey | #446 |
| VPN peer state, routers and phones; the device map stopped updating on 20 December | #453 |
| Backup and off-host state of home automation | #453, #454 |
| Whether Herd's Agenda connection to DomusMind should be active; no authorization exists today | #451 |
| Whether the hosted assistant provider works, and its data terms | #444, #454 |
| Size of the Herd pack's state | #454, #455 |

## Method

Repository facts come from `git` objects at the revisions above, the GitHub API and CI logs. Operational facts come from read-only commands and catalogue queries. No build, test, deployment or model call was made for this inventory, and no credential or family content was copied. The author rechecked the local-only branches, closed pull requests, running-versus-`main` differences, ledger call sites and scheduled backups directly.
