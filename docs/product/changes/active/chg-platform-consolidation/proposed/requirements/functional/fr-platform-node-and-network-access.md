---
id: FR-PLATFORM-NODE-AND-NETWORK-ACCESS
type: functional-requirement
title: Map real nodes and govern network and node capabilities
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Distinguish observed nodes/VPS/VPN/router/satellite/mobile facts from desired topology; retain private
    host inventory in infra.
- id: CASE-2
  scenario: Record trust zones, addressing/discovery, node identity, intermittent behavior and operation permissions.
- id: CASE-3
  scenario: Reuse existing observers and qualify current node/service coverage, freshness, denial and unavailable
    states without assuming every device is installed.
- id: CASE-4
  scenario: Remote actions require explicit grants and auditable results; a read-only observation is not permission
    for repair or device control.
---

## Requirement

The platform MUST distinguish actual node/VPS/VPN/router/satellite/mobile inventory from desired topology, reuse existing monitors and support explicit identity, trust zones, addressing, intermittent connectivity and operation grants. Host-specific inventory/secrets remain in infra authority; source observation is not permission to repair or control a node.

## Rationale

Inventory actual fixed, remote and intermittent devices and reuse existing Rust monitors/agents through bounded platform contracts. Tracking: [#453](https://github.com/juangcarmona/domusmind/issues/453)
