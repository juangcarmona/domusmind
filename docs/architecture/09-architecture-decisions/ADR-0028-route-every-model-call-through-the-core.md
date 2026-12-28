---
id: ADR-0028
title: Route every model call through the core
status: Accepted
date: "2026-12-24"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0028: Route every model call through the core

The owner decided this on 24 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445), after an independent review found that nothing enforced the provider the core chose. It changes the communication of [ADR-0017](ADR-0017-platform-containers.md).

## Context

The product allows a hosted model only when a manager selected that provider, and requires local processing for any request that involves a household document, including earlier messages that contain document content. In the first version of [ADR-0017](ADR-0017-platform-containers.md) the agents host called the model gateway directly, so a run could start on a hosted model and then add document passages to it. The owner wants freedom to run any mix of models (a gateway such as LiteLLM, llama.cpp servers, or several) without DomusMind depending on that choice.

## Decision

1. **The core is the only caller of models.** It exposes an OpenAI-compatible endpoint to the agents host, so agents use an ordinary `IChatClient`.
2. **Models are configured endpoints, not a product.** The deployment configures OpenAI-compatible endpoints; for each, DomusMind records only its name, its models and whether it is local or hosted. Whether a gateway, llama.cpp or several sit behind them is the deployment's concern.
3. **The core decides before the first call of a run.** A run uses only local endpoints when its agent may use any document tool or search, or when its request or loaded history contains document content. Otherwise it may use a hosted provider that a manager allowed. If no allowed endpoint can answer, the call is refused; the product never falls back to another provider.
4. **Document content is marked where it is stored.** A message, answer or memory that was built from document content is marked when the core stores it. A hosted run never receives marked messages: they are left out of its history, or the run is processed locally, as the product allows.
5. **Endpoints accept calls only from the core.** Local endpoints are configured to keep no prompts. A hosted provider's retention is its own terms; the manager sees the provider before selecting it.

## Alternatives considered

- **The agents host calls the models itself.** Nothing outside the agents host could stop a run that received a document from using a hosted model.
- **Per-work keys on a gateway.** It ties DomusMind to one gateway product, and a key cannot follow a run that receives a document halfway through without the core revoking it during the run.

## Consequences

- One more hop for each model call, negligible at a family's volume.
- The core records which endpoint each call used, without the content.
- Adding a model or a provider is deployment configuration plus, for a hosted one, a manager's choice in DomusMind.

## References

- [ADR-0017](ADR-0017-platform-containers.md), [ADR-0022](ADR-0022-agents-pull-work-and-use-typed-core-tools.md)

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
