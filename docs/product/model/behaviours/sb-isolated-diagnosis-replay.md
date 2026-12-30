---
id: SB-ISOLATED-DIAGNOSIS-REPLAY
type: structured-behaviour
title: "Recovery preserves the one execution"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "An execution was reserved before a node restart"
when: "The same execution is delivered again"
then:
  - "The journal and process are reconciled under the same identity"
  - "No second CLI process starts"
---

## Intent

Recovery preserves the one execution.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
