---
title: Target platform context
description: Accepted C4 landscape and context of DomusMind as one platform, decided with the owner on 23 December 2026.
---

# Target platform context

**Accepted target, not current state.** Accepted by the owner on 23 December 2026 in [#445](https://github.com/juangcarmona/domusmind/issues/445). The [current context](README.md) describes what runs today. [ADR-0016](../09-architecture-decisions/ADR-0016-one-dotnet-platform.md) to [ADR-0020](../09-architecture-decisions/ADR-0020-migrate-incrementally.md) record the decisions.

## Landscape (C4 level 0)

DomusMind is one software system. Its agents and its knowledge are parts of it, not neighbouring systems.

Monitoring, backups, VPN and the machines' own setup belong to the deployment, not to the product. Where DomusMind is reachable from, for example through a public edge, is a deployment choice too: the software only requires that it runs behind an HTTPS proxy, and that the proxy passes TLS through, by hostname, for the node program's endpoint ([ADR-0019](../09-architecture-decisions/ADR-0019-reach-machines-through-an-outbound-node-program.md)).

## Context (C4 level 1)

```mermaid
flowchart LR
    accTitle: Target context of DomusMind
    member["Family member<br/>(adult or child)"]
    manager["Household manager"]
    operator["Platform operator"]

    dm["DomusMind"]

    telegram["Telegram"]
    idp["OIDC provider<br/>(for example Keycloak)"]
    ha["Home Assistant<br/>(one per home)"]
    nc["Nextcloud"]
    models["Model providers<br/>(local; hosted if chosen)"]
    outlook["Microsoft Outlook"]
    web["Public web pages"]
    metrics["Prometheus and Loki"]
    nodes["Machines<br/>(node program on each)"]

    member -- "asks, decides, is told<br/>(Telegram and web)" --> dm
    manager -- "settings, permissions,<br/>invitations, opens homes" --> dm
    operator -- "connects systems,<br/>observes and changes machines" --> dm

    dm <-- "messages both ways" --> telegram
    member -- "signs in" --> idp
    dm -- "validates sign-in" --> idp
    dm -- "reads and acts,<br/>on request only" --> ha
    dm -- "stores and reads<br/>family files" --> nc
    member -- "personal files" --> nc
    dm -- "requests" --> models
    dm -- "reads calendars" --> outlook
    dm -- "reads, sends no<br/>family data" --> web
    dm -- "reads metrics and logs" --> metrics
    nodes -- "calls out: requests,<br/>results, confirmed actions" --> dm
```

| Neighbour | What passes | Who starts |
| --- | --- | --- |
| Telegram | Messages in conversations the family set up | Both |
| OIDC provider | Sign-in; DomusMind issues no passwords | The person, then DomusMind |
| Home Assistant | Readings, camera images and confirmed actions; Home Assistant's own automations stay there | DomusMind, for a person's request |
| Nextcloud | Family files, through a technical account; members also use it for personal files | DomusMind |
| Model providers | Requests; hosted only when a manager chose the provider | DomusMind |
| Microsoft Outlook | Calendar entries, read only | DomusMind |
| Public web pages | Public lookups, without family data | DomusMind |
| Prometheus and Loki | Metrics and logs about machines and services | DomusMind |
| Machines | Observations and listed actions, through the node program | The machine |

<!-- pdac:cite id="CON-PRODUCTION-OIDC-SIGN-IN" digest="sha256:eb9059ccb8ca63b54036bb940fc2b5c472e06357b2e2084a9ad7900c88b490a3" -->
<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513" -->
<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->
<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:6539b699e0f505e07a405174d6de0f73c2dc824b04471c9429d3a66595119252" -->
