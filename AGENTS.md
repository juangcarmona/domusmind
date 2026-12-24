# Agent instructions

Platform planning is coordinated by [issue #442](https://github.com/juangcarmona/domusmind/issues/442). The owner selected one DomusMind product and monorepo with household, agent and knowledge subsystems; the current implementation and deployment remain migration inputs. Read `docs/product/family-platform-review.md` and `docs/engineering/platform-442-refinement.md` for the consolidated proposal, source map and readiness gates. Product intent is the what; ArcShape architecture is the how. Their accepted, versioned decisions govern derived specs and implementation. Unattended execution and incremental local promotion must satisfy #456's qualified standing policy; draft proposals, current code and model output cannot silently redefine intent or expand authority.

The current household application is a domain-centric, API-first modular monolith. Read `docs/README.md` and the relevant product model, OpenSpec, architecture, ADR, and design documents before changing behavior. Product intent changes through a Product Change; accepted ADRs and `docs/design/surface-system.md` govern architecture and visual decisions. Lighthouse profiles are engineering guidance and do not replace those authorities. Map visual profile roles to DomusMind’s existing application tokens; its surface system and palette remain canonical.

Expose explicit contracts rather than domain entities, use explicit mappings and EF Core directly, and preserve the internal application mediator. Commands affect one aggregate; cross-module collaboration uses persisted domain events. Authentication and member identity remain separate. Keep framework dependencies out of the domain.

The core is moving, one module at a time, to the structure of ADR-0023 to ADR-0026 in `docs/architecture/09-architecture-decisions/`:

- Each module is its own assembly, `DomusMind.Modules.<Name>`, with its own PostgreSQL schema and DbContext. Other modules and the agents host use only its `.Contracts` assembly.
- Each use case is one file holding its Minimal API endpoint, command or query, validator and handler. One handler per file; commands, queries and handlers are internal.
- Commands and queries run through the fixed decorator chain: logging, validation, handler. Logs never contain household content.
- Roslyn analyzers and architecture tests enforce these rules. Fix the code rather than suppress a rule; a suppression needs a reason, an owner and a review date.

A module that has not moved yet keeps its layer folders and thin controllers in `DomusMind.Api`. Write new modules in the new structure, and do not add new code to the old form of a module that is being moved.

Use the existing vertical slices and product terminology. Do not invent missing business rules. Keep changes small and verify the affected paths; `docs/devops.md` lists the repository checks. ProductShape, OpenSpec and ArcShape own their generated integrations: regenerate them through their CLIs rather than editing managed files by hand.

Provider-managed agent integrations may project separate artifacts for Codex and Claude. Preserve their manifests and use the provider's update command to keep those projections current.

Lighthouse's worker workflows require operator provisioning and explicit owner authorization. Do not enable automation, register runners, write provider settings, integrate, merge or deploy without the applicable approval. The worker harness checkout belongs in `.lighthouse-harness/`; DomusMind owns `tools/`.
