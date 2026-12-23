---
id: FR-PLATFORM-MANAGED-INTEGRATIONS
type: functional-requirement
title: Integrate Telegram and multiple Home Assistant instances through bounded contracts
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Compare supported APIs, MCP and event streams per capability; publish a Home Assistant multi-instance
    coverage matrix with explicit gaps.
- id: CASE-2
  scenario: Resolve the authorized home/room/sensor and return units, freshness and source; ambiguous or unavailable
    readings are not replaced with outside weather.
- id: CASE-3
  scenario: The Telegram receiver decision preserves one owner/checkpoint per bot, current audience/actor checks,
    confirmation, uncertain delivery and rollback.
- id: CASE-4
  scenario: Configured/installed/enabled/granted/verified are separate states; source revocation and contract drift
    prevent further unauthorized use.
---

## Requirement

Integrations MUST define supported APIs/MCP/events, credential custody, source authority, capabilities, failure behavior and observability. Reuse existing Telegram and Home Assistant work and support multiple Home Assistant instances through an explicit coverage matrix. A receiver handover MUST preserve one continuous owner per bot, current audience/actor checks, checkpoints, in-flight work and rollback.

## Rationale

Provide a reusable integration layer with explicit identity, credential custody, capability coverage, failure handling and observability. Tracking: [#451](https://github.com/juangcarmona/domusmind/issues/451)
