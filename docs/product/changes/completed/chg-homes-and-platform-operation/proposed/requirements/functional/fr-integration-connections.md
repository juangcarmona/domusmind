---
id: FR-INTEGRATION-CONNECTIONS
type: functional-requirement
title: "Show and enforce what each connection may do"
status: draft
derived-from:
  - UC-MANAGE-INTEGRATION-CONNECTION
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
verification:
  - scenario: "A connection with a valid credential and no permission is shown as configured and enabled but not authorized; agents cannot use it."
  - scenario: "An external system changes an operation; it is blocked until reviewed."
  - scenario: "The operator disables a connection during a request; its result is not shown."
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Requirement

The product MUST keep a reviewed list of operations for each connection and refuse any other. It MUST show separately whether each operation is configured, enabled, authorized and verified. It MUST support several connections of the same kind with independent identity and permission.

## Rationale

The operator can then explain a failure and stop one system without affecting the rest.
