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
    - BR-HOME-ACCESS
    - FR-HOME-ACTIONS
    - UC-CONTROL-HOME-DEVICE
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
