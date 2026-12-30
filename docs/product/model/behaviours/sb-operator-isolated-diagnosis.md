---
id: SB-OPERATOR-ISOLATED-DIAGNOSIS
type: structured-behaviour
title: "The operator receives an isolated attributable diagnosis"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "The operator owns an enabled isolated-diagnosis profile"
  - "Its selected node permits the profile and memory, load and uptime readings"
when: "The operator explicitly requests isolated diagnosis"
then:
  - "One qualified engine reads only the attributed evidence bundle"
  - "The result identifies node, executor, engine version, sources and observation times"
  - "The machine and shared repositories are unchanged"
---

## Intent

The operator receives an isolated attributable diagnosis.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
