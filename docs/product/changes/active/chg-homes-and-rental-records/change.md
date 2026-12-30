---
id: CHG-HOMES-AND-RENTAL-RECORDS
type: product-change
title: Manage dwellings, connected homes and rental records in DomusMind
status: draft
base-revision: 'e40c31d'
operations:
  add:
    - TERM-DWELLING-MONITORING-MODE
    - LC-DWELLING-MONITORING-MODE
    - TERM-DWELLING
    - TERM-DWELLING-INTEREST
    - TERM-DWELLING-USE-PERIOD
    - TERM-DWELLING-AUTOMATION
    - TERM-HOME-ACTION-AUTHORIZATION
    - TERM-RENTAL-DOCUMENT-SUMMARY
    - BR-DWELLING-RELATIONSHIPS
    - BR-HOME-ADVANCE-AUTHORIZATION
    - BR-RENTAL-RECORD-EVIDENCE
    - UC-KEEP-DWELLING-RECORD
    - UC-MANAGE-DWELLING-AUTOMATION
    - UC-PREPARE-DWELLING-RECORDS
    - FR-DWELLING-RECORD
    - FR-DWELLING-CATALOGUE
    - FR-DWELLING-AUTOMATION
    - FR-DWELLING-RENTAL-EVIDENCE
    - SB-DWELLING-SAME-DEVICE-NAME
    - SB-DWELLING-REVOKED-APPROVAL
    - SB-DWELLING-AWAY-PARTIAL-CLIP
    - SB-DWELLING-RENTAL-COOWNERS
    - LC-DWELLING-AUTOMATION
  modify:
    - BC-HOMES-AND-OPERATION
    - BC-HOUSEHOLD-ASSETS
  remove: []
---

## Problem

The product defines access to connected homes and separately recognizes property assets and locations. A household cannot yet declare all its dwellings in one place, distinguish use from ownership, manage the breadth of its Home Assistant capabilities or assemble its rental evidence for a tax year.

## Intended Product Outcome

DomusMind is the household entry point to its habitual residence, secondary residences it uses or helps manage, and dwellings it owns and rents out. A dwelling has its own identity and dated use and interests. Ownership, responsibility and operational access are independent. Household members initially share the dwelling view. Per-dwelling permissions for parents, owners and explicitly authorized members are the target for a later phase.

Members can optionally connect a Home Assistant installation to each dwelling and discover its authorized inventory. DomusMind presents coverage for current and future device types and exposes supported history, controls, recording, scenes, scripts and automation management. Home Assistant performs device integration and local execution. Agents can discover authorized capabilities through DomusMind and ask for action, request approval or act under a current bounded authorization.

The first operating journey builds on [#451](https://github.com/juangcarmona/domusmind/issues/451): two connected dwellings, temperature and humidity, camera viewing and recording, thermostat and air-conditioning controls, then an away workflow. The inventory accommodates later switches, lights and radiator controls. The separate rental journey remains useful without a connection. It begins with monthly rent, uploaded documents, reviewed extracts, expenses, contacts, insurance and basic maintenance. A year-end view groups amounts and evidence by dwelling and year, with ownership shares, use periods and gaps for review. Uploaded contracts supply details and evidence. This change introduces no contract authoring or contract workflow.

## Rationale

A secondary residence can belong to relatives and a rental can have one owner or co-owners. Treating a connection or a title record as the dwelling loses those cases. A shared catalogue and a single entry point reduce repeated setup and let members and agents resolve the intended house before acting.

The automation rollout should begin with explicitly approved, narrowly bounded effects. Candidate approvals bind one household, dwelling, actor, current targets and parameters, trigger or time window and expiry. Compare direct confirmation, advance approval of a bounded routine and explicit arming of a reviewed security workflow. Blanket authority for a whole integration makes changes in device availability and scene composition unpredictable.

The away workflow must make arming and each effect observable. Review per-camera detection and recording support, alarm target, the notification channel and the approved recipients. Report the recording and each destination separately, including partial success. Assess access, retention and deletion together with replication. Reolink capability depends on the camera or recorder and settings. See [Reolink](https://www.home-assistant.io/integrations/reolink/) and [Camera](https://www.home-assistant.io/integrations/camera/).

Fiscal preparation needs original evidence, dates, amounts, distinctions between repairs and improvements when known, use periods and applicable ownership shares. A reviewable annual dossier supports this goal. It does not certify deductions or generate a filing. See [AEAT on individualization](https://sede.agenciatributaria.gob.es/Sede/ayuda/manuales-videos-folletos/manuales-practicos/irpf-2025/c04-rendimientos-capital-inmobiliario/individualizacion-rendimientos-capital-inmobiliario.html) and [AEAT on expenses](https://sede.agenciatributaria.gob.es/Sede/vivienda-otros-inmuebles/tributacion-arrendador-viviendas-otros-inmuebles/calculo-rendimiento-alquiler-inmueble/gastos-deducibles.html).

## Affected Product Areas

- Household Assets owns the dwelling and its location, use and interests. This change works with the existing property Asset rather than creating a second asset register.
- Homes and Operation owns connections, the device catalogue, controls, supported automation management and action policy. Family and channel rules govern access and disclosure.
- Documents owns original evidence and source-linked extraction. The proposed Household Finances scope must be reconciled with rental income and per-dwelling expenses before this change is accepted. See [#256](https://github.com/juangcarmona/domusmind/issues/256).
- Agents discover capabilities through DomusMind. Agenda can show authorized dated records from their owning modules.

Ordinary confirmed device operations are governed by BR-HOME-ACCESS, FR-HOME-ACTIONS and UC-CONTROL-HOME-DEVICE. The dwelling view is a proposed additional entry point for those operations. Advance authorization, recordings and automation management remain separate proposals in this draft and require their own review before they can extend the accepted behaviour.

## First review stage — Dwelling records

This stage proposes the first delivery of #526 for separate review. The later use cases reference the same dwelling terms, so the artifacts stay together in this draft while those terms are pending. Once the scope and rules below are approved, extract the dwelling-record artifacts into a Product Change for that stage, apply it through the normal approval process, then rebase this broader draft on the accepted dwelling records.

### Scope

- Keep a household-scoped dwelling record with a stable identity, name, Location and dated use periods. It can represent a habitual or secondary residence, including a relative's home, before any device integration or ownership record exists.
- Reuse the household's Locations and allow an optional link to a Property Asset in Inventory. Show the dwelling and its use history together in DomusMind.
- Defer dwelling interests and ownership shares, contacts, obligations, documents, rental evidence, Home Assistant connection links and device operations to later stages.

### Proposed rules for approval

- Linked members may read the shared dwelling records of their household. A household manager may create a dwelling, change its name or links and maintain its use periods. Access remains household-scoped. A family relationship, ownership interest or existing Asset association confers no additional permissions.
- A dwelling uses one Location from its own household. Several dwellings can share a Location. Its optional Property Asset must also belong to the same household, and each eligible Property Asset can be linked to one dwelling in this stage. A property with several residential units can register those dwellings without an Asset link. Creating a dwelling does not duplicate its Location or Property Asset. Unlinking the Asset preserves the dwelling's identity and history.
- Record use as habitual residence, secondary residence, rented out or vacant. These describe how the dwelling is used. Recording a rented-out use period creates no financial record or ownership interest. Periods use calendar dates with an inclusive start and an optional exclusive end. The end must be later than the start, periods for one dwelling cannot overlap, and at most one can have an open end. Gaps indicate that no use was recorded.
- Recording a succeeding use can end the current open period on the new period's start date. Earlier periods remain visible. A manager can explicitly correct an earlier interval when the resulting periods still pass the same date checks. Reject edits based on an outdated record so that concurrent edits cannot overwrite use history.

### Stage acceptance

- A manager registers a secondary residence belonging to relatives using an existing household Location. The dwelling has its own identity without ownership details, a Property Asset or an integration. A linked member can see the record.
- A manager links and unlinks an eligible Property Asset. The existing Inventory and Location records retain their identities. An Asset or Location in another household and an Asset already linked to a different dwelling are refused. Two dwellings can share a Location.
- An ordinary linked member cannot change a record. A member of another household cannot read or change it.
- Changing a dwelling from habitual use to vacant leaves both periods visible under the same identity. A same-boundary transition is accepted. An overlap, invalid end date or stale edit is refused without modifying either period. A valid explicit correction preserves the rest of the history.

## Open Questions

- Which routine operation types are eligible for advance authorization in the first version, with what expiry defaults? Which members may grant approvals and arm or disarm recording and alarm workflows?
- What confirms that a dwelling is armed, which alarm and notification channels should be available initially, and which clip destinations, access policy, retention period and deletion behaviour should apply?
- How much of Home Assistant's automation editor should DomusMind support in its first delivery, and how should it present unsupported actions, external edits and their effects?
- Which initial annual export format and optional fiscal identifiers are needed? Which acquisition or improvement details should be captured now beyond rental receipts and expenses?

## Product Acceptance

- A household can declare a habitual dwelling, a secondary dwelling belonging to relatives and three rentals, two singly owned and one co-owned. Use and ownership changes preserve history.
- Two connected dwellings can have the same room and device names. An ambiguous request is clarified before execution. Temperatures and cameras are available by dwelling, subject to capability and permissions; recording reports its outcome.
- The member can arm one reviewed away workflow. Person detection triggers the approved effects and the resulting incident shows the clip and each permitted delivery or storage result.
- An agent with expired or revoked authorization sends no action. A changed scene cannot silently inherit authorization for new effects.
- A rental without Home Assistant accepts a contract, insurance or expense document, makes extracted fields reviewable and produces a dated annual record with evidence, amounts and shares. Monthly rent assumed paid remains distinguishable from a verified receipt.

## Out of Scope

Contract negotiation, authoring, signature, tenant portal, rent collection, arrears management, bank reconciliation, automated tax filing, device drivers and deployment decisions.
