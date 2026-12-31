---
id: ADR-0024
title: Consolidate product and source while retaining justified runtime boundaries
status: Proposed
date: "2026-12-23"
deciders: []
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0024: One product and source repository, explicit runtime boundaries

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted; [ADR-0016](../ADR-0016-one-dotnet-platform.md) and [ADR-0017](../ADR-0017-platform-containers.md) propose to replace it. Numbers in this file use the old numbering.

## Context

The owner selected DomusMind as the product/monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442), superseding [ADR-0019](ADR-0019-compose-independent-platform-products.md)'s earlier proposed recommendation to keep three product repositories. The original ADR remains preserved. The current modular household app, native agent process and Rust knowledge service remain observed source/deployment inputs. Their precise migration topology is not accepted by this document.

## Proposed realization of the selected direction

Keep household domain rules in their owning .NET modules, preserve agent/knowledge responsibility boundaries and bring useful source history under one repository with coherent root/subsystem guidance. Select independent processes, artifacts, databases and compatibility policies from the quality scenarios rather than repository layout. Aspire is the development composition foundation; supported versions/interoperability and production packaging need verification.

Keep current external contracts during migration, validate affected components/dependents and end-to-end flows, and retain distinct deployment/recovery authority in the private infrastructure repository. Compare direct calls, existing durable jobs and broker/event cases under actual delivery requirements; RabbitMQ is not preselected. Stored evidence/memory/skills do not grant capabilities. Current production receiver and data authority remain until verified cutover.

## Alternatives and remaining decisions

Separate product repositories were the previous recommendation; owner direction now selects consolidation. Runtime choices still include the modular household app with independent agent/knowledge processes, justified additional services, and co-hosting where supported. No mandatory microservice split, single process, database count or broker follows from the monorepo. #445 owns the full ADR/arc42 package, measurements and tradeoffs.

## Consequences

The shared change can be reviewed and tested coherently, with explicit ownership of common contracts. Imports must preserve useful history/licenses and current permissions, retirement journals and rollback. Archival waits for verified migration. This ADR stays Proposed; it does not claim product apply, source import or production promotion.

## Draft product references

[CHG-PLATFORM-CONSOLIDATION](../../../product/changes/completed/chg-platform-consolidation/change.md), its [source map](../../../product/changes/completed/chg-platform-consolidation/source-map.md) and [refinement agreement](../../../engineering/platform-442-refinement.md) define the proposal. Canonical digest citations must be emitted against the approved model after authorized apply; draft links are not forged accepted-model citations.

## Intent-governed delivery proposal

The owner requires ProductShape what and ArcShape how to form a reviewed, versioned baseline before unattended execution. [#456](https://github.com/juangcarmona/domusmind/issues/456) qualifies bounded agents and incremental local promotion against that baseline, derived specs, current policy and actual evidence. Stale inputs stop the run; Product Changes/ADRs evolve the sources before work resumes. No new automatic merge/deployment authority is activated by this proposed ADR.
