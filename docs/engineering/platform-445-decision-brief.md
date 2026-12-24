# Decisions prepared for platform architecture (#445)

This brief hands [#445](https://github.com/juangcarmona/domusmind/issues/445) the questions about **how** to build the platform, with the evidence each one needs. It chooses nothing. Decisions are recorded as ADRs in [section 09](../architecture/09-architecture-decisions/README.md), and archived [ADR-0024](../architecture/09-architecture-decisions/archive/ADR-0024-integrated-platform-and-runtime-boundaries.md) stays Proposed until then.

Inputs: the [#443 inventory](platform-443-baseline.md) for what exists, and the three Product Changes for what is wanted, starting with [scope and family conversation](../product/changes/completed/chg-platform-consolidation/change.md). #445 can compare options now. It can accept a decision that depends on product text only after the owner accepts that text.

## Fixed inputs

These come from the owner or from accepted decisions. They are not reopened here.

- One product and one public monorepo. infra.homelab stays private and separate.
- Aspire is the base for composition and development. The platform includes .NET with Microsoft Agent Framework, React with TypeScript, and Rust.
- The household core stays a modular monolith with its own rules (ADR-0001 to ADR-0008).
- DomusMind owns the only interactive Telegram receiver and stores conversations in its own database ([ADR-0015](../architecture/09-architecture-decisions/ADR-0015-keep-one-telegram-receiver-and-store-conversations.md)).
- Herd stops being a separate product and becomes a module of the DomusMind backend. Whether it runs inside the monolith or as its own process is open (A3).
- The local installation is the only known one. It can be reset, and no way back to the old version is needed (D25). Keeping its data is preferred, not required.
- A monorepo does not decide the number of processes, databases or artifacts. RabbitMQ is a candidate only. The owner chose Nextcloud for the household's files on 23 December 2026 ([#248](https://github.com/juangcarmona/domusmind/issues/248)).

## Verified versions

Checked on 23 December 2026 against package registries and official documentation. Nothing was built.

| Component | In use | Published | Consequence |
| --- | --- | --- | --- |
| Aspire | DomusMind 13.6.1, Herd 17.0.0 | 17.0.2 | [Only the latest release is supported](https://aspire.dev/support/). Support for 13.6 ended on 18 November 2026, so staying on it is not a supported option |
| Rust in Aspire | Not used | `Aspire.Hosting.Rust`, preview for 17.0 | The [official integration](https://aspire.dev/integrations/frameworks/rust/rust-get-started/) replaces the Community Toolkit package from 13.6. Running YAKER as a container avoids a preview package |
| Ollama in Aspire | Community Toolkit 13.4.0 in DomusMind | Beta for 17 | Upgrading Aspire needs a beta, a container or the removal of this resource |
| Keycloak in Aspire | A plain container in DomusMind | Preview only | Keep the container unless the preview adds something needed |
| Microsoft Agent Framework | Herd 1.28.0 | 1.29.0 stable; its hosting package is a preview | The core can be used. Avoid the preview hosting package unless it is needed |
| .NET | 10 | 11.0.1 | .NET 10 is supported until November 2028. No reason to move with the import |
| PostgreSQL and pgvector | 17 in both; pgvector only in YAKER | Not checked | One shared development image would need pgvector |

## Decisions

"Needs" names what blocks acceptance, not what blocks analysis.

### Boundaries and source

| ID | Question | Options | Evidence and constraints | Needs |
| --- | --- | --- | --- | --- |
| A1 | How is imported source laid out? | One directory per subsystem; or by language | Path collisions rule out a root merge. DomusMind's CI filters depend on current paths, and renaming jobs breaks required checks | Nothing |
| A2 | How is history kept? | Merge the original commits under a prefix; rewrite paths; or a snapshot with an archive link | Rewriting changes commit IDs that YAKER's CI and DomusMind's documents cite. The source proposals exist only on branches | Licence for Herd and YAKER |
| A3 | Where does Herd run, and which processes exist? | A module inside the monolith; a DomusMind module in its own process; or the current separate services | The owner wants Herd as a module of the backend and leaves this open: "No sé si un microservicio aparte o otro módulo dentro del monolito." Agents read untrusted text and share a model, and the Agenda kept working while they were down. BR-DIRECT-READS-WITHOUT-AGENTS must hold. Chats now needs the agents from the web app too | Platform change |
| A4 | How are contracts shared? | One schema with generated clients; shared fixtures; or duplicated types | The `herd-family-intent/0.2` fixtures already differ between repositories. YAKER publishes OpenAPI, and DomusMind's client is hand-written | Nothing |
| A5 | How do ADRs from three repositories come together? | Renumber on import; keep subsystem folders; or keep old records as history and index them | Numbers overlap, and DomusMind uses 0014 twice. Herd ADR 001 and YAKER's CON-INDEPENDENCE need explicit supersession | A1 |

### Data and authority

| ID | Question | Options | Evidence and constraints | Needs |
| --- | --- | --- | --- | --- |
| B1 | How many databases and servers? | One server with separate databases and roles; one server per subsystem | No subsystem shares a database. Family and research search are not fully separate deployments | Recovery time and data limits |
| B2 | Where do removal records live? | Keep two (DomusMind ledger, YAKER journal); one shared record | Both must outlive a database restore. The ledger does not record the first sharing decision. Backup coverage differs; see the private record | Documents change |
| B3 | What replaces local JSON and SQLite in Herd? | Keep and back up; move to PostgreSQL | It must join the backup set in either case. It includes topic names from the household | Size of that state |
| B4 | How does memory learn that household data changed? | Read the current record each time; events from DomusMind; periodic check | No source defines it. FR-AGENT-MEMORY forbids treating remembered facts as current until it is decided | Agents change, #448 |
| B7 | How are files and copies protected at rest, and who holds the keys? | Host encryption; encrypted copies; both | The daily copy goes to a second home. A restore needs the key outside the failed machine | Owner |
| B5 | How do Nextcloud and DomusMind work together? | Nextcloud's own interfaces and events; a shared folder on disk; a periodic check | **Nextcloud holds the files: decided.** Open: how DomusMind learns about a change or a permission in time, how it saves and moves files as the member who asks, and what happens to the current private volume | Documents change, #248 |
| B6 | Who reads scanned pages? | DomusMind; Herd; YAKER | Proposals disagree. Work must be local, bounded and separate from answering. An unpublished YAKER branch holds related work | Documents change |

### Interaction

| ID | Question | Options | Evidence and constraints | Needs |
| --- | --- | --- | --- | --- |
| C1 | Which steps wait and which run later? | Direct call; durable work in the owner's database; broker | Family answers need a direct reply. Processing, retirement and publication already use durable database work. **No current case needs a broker** | A measured need |
| C2 | What are the delivery guarantees? | At-most-once effects with recorded uncertainty, as today; exactly-once claims | BR-TELEGRAM-DELIVERY and BR-FAMILY-ACTION-CONFIRMATION forbid blind repetition | Platform change |
| C3 | How do services identify each other? | Keep mutual TLS to Herd and tokens to YAKER; use one mechanism | Two mechanisms work today. Family and research should follow the same rule | Nothing |
| C4 | How do agents reach models? | Direct local calls; through LiteLLM | Herd calls directly. The gateway's local chat route fails, and three workloads share one model without coordination. D5 allows a hosted model except for documents | Platform change |
| C5 | How are skills packaged, evaluated and rolled back? | Files in the repository with a pinned catalogue; a database catalogue | Herd pins a skill catalogue today. Runtime activation and release may need to differ. D12 adds an independent verifier that measures the reach of a change; nobody has defined how | Agents change, #449 |
| C7 | How do actions reach a home? | Home Assistant's API; its MCP server; events | Every action is confirmed, sent once and checked against the reported state. Locks and alarms accept only a signed-in adult from the web app | Agents change |
| C6 | How do operator pages authenticate people? | Household identity provider; another mechanism | The agents change needs a permission for each person. Herd's accepted definition has none | Agents change |

### Operation and migration

| ID | Question | Options | Evidence and constraints | Needs |
| --- | --- | --- | --- | --- |
| E1 | How is production packaged? | Registry images; local images; Aspire-generated Compose | Production uses local images pinned by ID, not the documented registry flow. Aspire in development does not decide this | A3 |
| E2 | How do versions stay compatible during an upgrade? | Release together; release separately with a compatibility table | One installation and no rollback needed (D25), so releasing everything together is enough for now. Backup tooling pins exact versions | A4, E1 |
| E3 | What starts after a power cut, and in what order? | Host services; container policies; one supervisor | Three of four supporting services needed manual work on 22 December. The owner decided that everything starts by itself when power returns (D13) | Agents change |
| E4 | How is telemetry correlated without content? | Shared resource names and trace context | Not every service sends traces yet. Alerts need a review; see the private record | Agents change |
| E5 | In what order does production move? | Import only, then deploy unchanged; move one subsystem at a time | D25 accepts a reset and needs no rollback, so a clean installation is a real option. Compare it with moving the little data there is. Identity, certificates and linked Telegram accounts would have to be set up again | A1 to A4, E1 |
| E6 | Must family journeys wait for the import? | Keep the order; deliver #438 and #440 on `main` first | #438 and #440 depend on #446 and #447 in the tracker, although much of their code is already on `main` | **Decided** for #440 |

**E6 is decided.** On 23 December 2026 the owner chose to deliver the first family journeys (#440) on the current repositories, before the import. The import then has a tested baseline to preserve. Documents (#438) come after them, and their dependency on the import has not been discussed.

**Recommendation on A3, to be tested in #445:** one Herd module in the DomusMind solution, with its contracts and rules there, running in its own process at first. That gives one codebase and one definition, and an agent failure still cannot take the Agenda down. Moving it inside the monolith later would not change its contracts.

**New needs from D18 to D24.** The Telegram receiver must handle several conversations and see every message in them. Telegram offers bots no method to read earlier messages, checked on 23 December 2026 in its [Bot API](https://core.telegram.org/bots/api), so the last 100 have to be stored as they arrive. Bots receive all messages of a group only as administrators or with privacy mode off. Telegram also gives no full member list, only a count and single lookups, so each person has to identify themselves. Notices need something that decides when an agent looks at the household's information.

## Views #445 has to produce

- **Context:** family members, the operator, Telegram, Home Assistant, the identity provider, models, and what is outside.
- **Containers:** the chosen processes and their data, with logical services kept apart from physical machines. Host details stay private.
- **Sequences with a failure path:** an immediate shopping change with a repeated message and an Undo; a private question in Chats; a cited answer whose document is restricted halfway; a question with agents down; recovery after a power cut; an agent handoff with an expired entry; restoring an old backup with the latest removal records.
- **Contracts:** owner, version, compatibility rule and test for each.
- **Security:** isolation between households, members, agents and nodes; untrusted text; credentials; governed skill changes. Security findings about the current installation are in the private infrastructure record.
- **Quality:** each measure from the Product Changes, with its baseline and the threshold the owner agrees.
- **Migration:** import, build, cutover and rollback, with the [constraints already found](platform-443-baseline.md#cutover-and-rollback-constraints).

## Experiments to run first

Each is small, uses no production data and answers one question.

1. Build DomusMind's AppHost and installation bundle on Aspire 17. Decides the upgrade and the Ollama replacement.
2. Start YAKER from one AppHost as a container and through the Rust preview. Decides how Rust is composed.
3. Import Herd and YAKER into a throwaway clone under prefixes and run their checks. Decides A1 and A2 and shows what breaks.
4. Run the YAKER memory tests, alone and on top of its `main`. Decides whether that code is a starting point.
