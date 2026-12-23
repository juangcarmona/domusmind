---
id: FR-PLATFORM-COMPOSITION-AND-ARTIFACTS
type: functional-requirement
title: Run the polyglot platform through Aspire in development
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Use verified supported Aspire/.NET/MAF/Rust integration versions and explicit configuration/discovery
    contracts.
- id: CASE-2
  scenario: A documented local startup reports service dependencies, health/readiness and diagnostics with separate
    developer credentials.
- id: CASE-3
  scenario: Contract tests exercise at least one household request through agent/knowledge boundaries and distinguish
    stubs from real providers.
- id: CASE-4
  scenario: Provider outage has a bounded visible outcome; no developer startup creates a second production Telegram
    receiver or changes production routes.
---

## Requirement

The platform MUST use supported Aspire composition for development, with explicit .NET/MAF, React/TypeScript, Rust, discovery, configuration, dependency and health contracts. It MUST support justified independent artifacts/databases and compatibility during staggered releases. A monorepo MUST NOT imply microservices, one process, one database or automatic production deployment.

## Rationale

Give a clean checkout a supported, repeatable development composition for the household app, agents, Rust engine and required data services. Tracking: [#447](https://github.com/juangcarmona/domusmind/issues/447)
