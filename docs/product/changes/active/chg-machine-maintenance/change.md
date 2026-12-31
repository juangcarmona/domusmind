---
id: CHG-MACHINE-MAINTENANCE
type: product-change
title: Maintain machines with approved recipes and open work
status: draft
base-revision: '7865f19d'
operations:
  add:
    - TERM-MAINTENANCE-RECIPE
    - BR-MAINTENANCE-RECIPES
    - BR-OPEN-MACHINE-WORK
    - UC-MAINTAIN-MACHINE-WITH-RECIPE
    - UC-ASK-FOR-MACHINE-WORK
    - SB-RECIPE-SHOWS-BEFORE-APPROVAL
    - SB-RECIPE-RUNS-ON-SCHEDULE
    - SB-RECIPE-CHANGE-NEEDS-APPROVAL
    - SB-RECIPE-KEEPS-WORK-IN-USE
    - SB-MACHINE-WORK-SHOWS-CHANGE
    - SB-MACHINE-WORK-CONNECTION-RETURNS
  modify:
    - BR-MACHINE-CHANGES
  remove: []
unaffected:
  - id: BC-HOMES-AND-OPERATION
    cause: BR-MACHINE-CHANGES
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612
    reason: "Observation and single changes keep their rule. Only approved recipes gain an exception."
  - id: BC-HOMES-AND-OPERATION
    cause: BR-MAINTENANCE-RECIPES
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:50cc044b9f4fbcfce7cc6f92b1e59caf9321e0c54b62c98e4cf61e576953fbab
    reason: "The context already owns machines and their changes. Its text needs no change."
  - id: BC-HOMES-AND-OPERATION
    cause: BR-OPEN-MACHINE-WORK
    relationship: applies-to
    digest: sha256:6f6e0f7321bdcca2d21aad1e1add3390314a4a5f505705f168c9d011206708bc
    cause-digest: sha256:e1d2d9734affb488022f0d96507dbadc480d3c9ead0f617b5cf9546025ef139f
    reason: "The context already owns machines and their changes. Its text needs no change."
  - id: UC-ASK-OPERATOR-SURICATA
    cause: BR-MACHINE-CHANGES
    relationship: governed-by
    digest: sha256:bc81ffc45fe5dc9727b8395913114cd8d70b71fd3297634bbf2f2d1049b749ca
    cause-digest: sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612
    reason: "Observation and single changes keep their rule. Only approved recipes gain an exception."
  - id: UC-INSPECT-PLATFORM-NODES
    cause: BR-MACHINE-CHANGES
    relationship: governed-by
    digest: sha256:0080d30223dc6cff32793be97d70e59e4ec2d4434ed71b541b1ff93ac8d9715c
    cause-digest: sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612
    reason: "Observation and single changes keep their rule. Only approved recipes gain an exception."
  - id: UC-PREPARE-OPERATOR-REPOSITORY
    cause: BR-MACHINE-CHANGES
    relationship: governed-by
    digest: sha256:f52e13f927272df0b091718def0ece4ca1f5a7d6166189dc8eb62f78b7bdba44
    cause-digest: sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612
    reason: "Observation and single changes keep their rule. Only approved recipes gain an exception."
  - id: UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
    cause: BR-MACHINE-CHANGES
    relationship: governed-by
    digest: sha256:5072e3bfcda65e80293e3b9a16b51325c6b4d61b6cc73fed5d76f6230f5f55b3
    cause-digest: sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612
    reason: "Observation and single changes keep their rule. Only approved recipes gain an exception."
---

## Problem

The operator still enters each machine to clean and repair it. The operator's agents can read a machine and do one fixed action after a confirmation. Every change needs its own confirmation, so nothing can be maintained on a schedule, and an agent cannot do a task that is not on the fixed list.

## Intended Product Outcome

The operator approves a maintenance recipe once and it keeps a machine clean. The operator can also ask an agent for a task on a machine: it investigates there and shows the exact change before it makes it.

## Rationale

There are three levels. Looking needs no confirmation, as today. A recipe always does the same thing, so one approval can cover many runs. In open work the agent decides the steps, so the operator sees each change. The product defines the levels. Each installation decides its machines, its recipes and its limits.

## Affected Product Areas

Homes and operation, and the agents of the operator. The family sees no change.

## Open Questions

1. A recipe is approved for one machine. May the operator approve it for several machines at once?
2. How long are the records of the runs kept? The proposal is 90 days.
3. When an adult stops all agents, Owl asks whether to stop the agents of the operator too. Does that also stop the scheduled recipes? The proposal is yes.

## Product Acceptance

- Each behaviour of this change has a test that cites it.
- The first recipe is tried on a real machine: its list, one run after the approval, and one run on its schedule.
- Another installation can register its machines and recipes without changing the code.

## Out of Scope

Programs for the personal computers of the family, connections to outside services, and any recipe or machine of a particular installation.
