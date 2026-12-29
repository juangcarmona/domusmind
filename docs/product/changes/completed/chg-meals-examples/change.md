---
id: CHG-MEALS-EXAMPLES
type: product-change
title: Add the missing examples of Meals and say how a shopping list adds quantities
status: applied
base-revision: '6a76d977'
operations:
  add:
    - SB-MEALS-SHOPPING-LIST-ADDS-QUANTITIES
    - SB-MEALS-WEEK-START-REFUSED
    - SB-MEALS-OPEN-CURRENT-WEEK
    - SB-MEALS-INSPECT-SLOT
    - SB-MEALS-COPY-NOTHING-NOTICE
    - SB-MEALS-COPY-EXISTING-NOTICE
  modify:
    - FR-MEALS-WEEK-GRID-SURFACE
    - FR-MEALS-CREATE-PLAN
    - FR-MEALS-SHOPPING-LIST-DERIVATION
    - BR-MEALS-SHOPPING-LIST-CONSOLIDATION
    - SB-MEALS-SHOPPING-LIST-FROM-PLAN
    - BR-MEALS-PLAN-LIFECYCLE
    - LC-MEAL-PLAN
    - UC-MEALS-PROMOTE-PLAN
    - FR-MEALS-PLAN-LIFECYCLE
  remove: []
unaffected:
  - id: SB-MEALS-COMPLETE-PLAN
    cause: LC-MEAL-PLAN
    relationship: covers-transition.lifecycle
    digest: sha256:08951950b7877671ee1cb346b9314809f85446da13b0e2c2d2a20d933933dff4
    cause-digest: sha256:c0be7a266a8674cb80283bef86c7c2a817f17faeefa6d12c0e28af9f714d96c9
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-PROMOTE-TO-ACTIVE
    cause: LC-MEAL-PLAN
    relationship: covers-transition.lifecycle
    digest: sha256:00c29e33224aa20f29bfdcd053e2d751e458c2e1a7c741aa72b3d7fbc6574282
    cause-digest: sha256:c0be7a266a8674cb80283bef86c7c2a817f17faeefa6d12c0e28af9f714d96c9
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: FR-MEALS-SLOT-ASSIGNMENT
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: derived-from
    digest: sha256:7c02ee787691996b2cafed0e60c636487f906536247d3f5960e2beb8c18d786b
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-APPLY-TEMPLATE
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: governed-by
    digest: sha256:2d62181e6fc6fe0dedc0d942713adf63104020c991ef3db8b32acc114d53ce66
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-COMPLETE-PLAN
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: governed-by
    digest: sha256:cdd6abb43d60048cf809ac6eb2da61b4fc8e473eb01b285de5a3de079fe494c8
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-COPY-PREVIOUS-WEEK
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: governed-by
    digest: sha256:1afa37619a41616c6389f594c9cb4364ff6e6bdacc7c5744d3e15fbc0ae62ec6
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-CREATE-PLAN
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: governed-by
    digest: sha256:66ac90fb2f2596dc8da7299347b9a99411dfe406c769f49eeb2d5a0f409b15bd
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-UPDATE-SLOT
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: governed-by
    digest: sha256:a659fa4c170ec938919501335736ec5ea87ea35c81cc207d793db62e5a6c9d74
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: UC-MEALS-DERIVE-SHOPPING-LIST
    cause: BR-MEALS-SHOPPING-LIST-CONSOLIDATION
    relationship: governed-by
    digest: sha256:303aa9be7ed639ffbf4f8e4d202984c84439d3ddc61c1facc3c10a00f5bafc7f
    cause-digest: sha256:2e2d130d513bfb0102a0989f8b829ad8c7cd3500aa7e255252dc34607bf781dc
    reason: "It does not depend on how the quantities of an ingredient are added."
  - id: SB-MEALS-COMPLETE-PLAN
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: illustrates
    digest: sha256:08951950b7877671ee1cb346b9314809f85446da13b0e2c2d2a20d933933dff4
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-COMPLETED-PLAN-CANNOT-REOPEN
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: illustrates
    digest: sha256:f6f7e44250fdd98460c8f86d009a5c8188c5ef80e0ba4f55bd9eef9503387bcb
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-COMPLETED-PLAN-REJECTS-CHANGE
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: illustrates
    digest: sha256:0921f8b53e4f37e808c5b7afa96cd591ade940a41097e5f654dba0cd4e82a4b4
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-PROMOTE-TO-ACTIVE
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: illustrates
    digest: sha256:00c29e33224aa20f29bfdcd053e2d751e458c2e1a7c741aa72b3d7fbc6574282
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-WEEK-END-KEEPS-ACTIVE
    cause: BR-MEALS-PLAN-LIFECYCLE
    relationship: illustrates
    digest: sha256:52edaef6b36ef08e15b1866eaff69269b21585f4bce42e67704a50bed3e01225
    cause-digest: sha256:1cb710501585e8dd34fbfc4e79f5236e7db7fd65ea2cae9f9762557c1d0baad2
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: SB-MEALS-PROMOTE-TO-ACTIVE
    cause: UC-MEALS-PROMOTE-PLAN
    relationship: illustrates
    digest: sha256:00c29e33224aa20f29bfdcd053e2d751e458c2e1a7c741aa72b3d7fbc6574282
    cause-digest: sha256:fe738cea246516da5d266d1210e4604793b3a13075cd1abe501ce79beb5b1b72
    reason: "Only its examples or its description of the current state change, not what it requires."
  - id: JRN-MEALS-PLAN-THE-WEEK
    cause: UC-MEALS-PROMOTE-PLAN
    relationship: steps[].use-case
    digest: sha256:1ca92afdde559b5b4dc74423673bace6d67c62a826e7474e5321f033cb15b887
    cause-digest: sha256:fe738cea246516da5d266d1210e4604793b3a13075cd1abe501ce79beb5b1b72
    reason: "Only its examples or its description of the current state change, not what it requires."
---

## Problem

The model does not say how a shopping list combines the quantities of one ingredient. The rule about the start of the week has no example, and the Meals page has only plain scenarios, which a test cannot cite. Four artifacts still say that nobody can activate or finish a plan.

## Intended Product Outcome

A shopping list adds the quantities of the same ingredient and unit, and a recipe planned twice counts twice. The start of the week and the Meals page have examples.

## Rationale

The owner approved it on 29 December 2026. The product already added the quantities in this way.

One plain scenario stays in FR-MEALS-WEEK-GRID-SURFACE, about quick actions on a cell, because nobody has built them (#650).

## Affected Product Areas

Meals.

## Open Questions

None.

## Product Acceptance

- A test can cite an example for each of these points.

## Out of Scope

Weekly templates on the page and quick actions on a cell (#650).
