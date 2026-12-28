---
id: ADR-0019
title: Compose independent products around the household monolith
status: Proposed
date: "2026-12-21"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0019: Compose independent products around the household monolith

Archived on 23 December 2026 when the ADRs were renumbered. Not carried over: a proposal that was never accepted; [ADR-0016](../ADR-0016-one-dotnet-platform.md) proposes to replace it. Numbers in this file use the old numbering.

## Context

DomusMind, Yaker and Herd have differing domains, toolchains and failure modes. The household web app and IdP run on Node-Home. Search, agent inference and much of engineering operations run on Bastion. The owner prioritizes everyday household operation and wants room for research and development to reuse the platform.

## Decision

Propose keeping separate repositories, product definitions, CI and release trains. Keep household transactional capabilities in the modular DomusMind monolith. Consume Yaker and Herd as independent services behind optional feature boundaries. Each application owns its data and credentials. Document deployment composition, exact source or image references, service identities, ports, telemetry, backup and rollbacks in infra.homelab. Validate linked client/server changes through versioned wire contracts and an isolated platform smoke lane.

Keycloak authenticates browsers and named workloads with environment-specific issuers, audiences and credentials. Explicit application binding decides household membership. Herd enforces agent identity and exact grants independently of the human account and transport. Home Assistant controls its sensors and automation. Lighthouse supplies delivery policy and harness. Lighthouse Control Center observes GitHub and authorized operations. GitHub workflows and independent runtimes retain execution authority. Research uses a distinct data owner, consumer and retention policy and has no implicit access to household search.

Keep local inference available. Herd's approved direct route to NInfer may continue under its shared admission control. Use LiteLLM for centrally governed routes where that path is qualified. Family prompts and documents stay on the approved local route unless a separate disclosure and consent authorizes an exception. Publish product-neutral metadata telemetry under stable service, environment, node and trace identities.

## Alternatives considered

- A family monorepo with separate deployables makes synchronized edits and compatibility tests easier, at the cost of polyglot CI, common access and ownership policy, and coordinated versioning. The operational boundaries would still exist.
- An all-in-one executable reduces deployments but ties household availability to retrieval and model operations, complicates language boundaries and increases authority inside the same process.
- Extracting fine-grained household services adds distributed consistency, versioning, operations and recovery work for everyday family transactions.
- An infra composition lane supplies repeatable integration and promotion without imposing common source ownership.

## Consequences

- Service contracts need additive evolution, explicit versioning for breaking changes and an exact compatibility matrix. Producer and consumer publish independently.
- Node-Home remains a concentration point for family originals, identity and telemetry. Test recovery independently, and ensure the family application can continue authorized local work during a Bastion outage.
- Revisit repository organization if cross-repo paired changes repeatedly delay delivery after contract tests are in place. Revisit a runtime extraction when a measured resource, isolation or release need outweighs the operating cost.

## References

- [Accepted modular monolith](../ADR-0004-build-a-domain-centric-modular-monolith.md)
- [Production identity ADR](../ADR-0013-production-oidc-and-explicit-access-binding.md)
- [Homelab inventory at the reviewed revision](https://github.com/juangcarmona/infra.homelab/tree/fead648eff96bc7efbd12e93bff14d2238a08912)
