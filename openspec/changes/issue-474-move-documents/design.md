# Design

<!-- pdac-scope: cited -->

Follow the Languages assembly, DbContext, design-time factory, migration, host composition and test pattern from issue #474. ADR-0023 governs the assembly, Contracts boundary and schema; ADR-0024 governs analyzer and architecture checks; ADR-0025 governs dispatch; ADR-0026 governs endpoint placement; ADR-0027 governs removal reconciliation.

The host registers and migrates Documents after core migrations. A Documents migration moves each owned table to `documents`; Down moves it back. The core context ceases mapping those tables. Cross-module consumers use Contracts interfaces resolved by the host. Existing HTTP routes and authorization are the baseline for endpoint tests.

The six Documents tables move together: `household_documents`, `household_document_grants`, `household_document_revisions`, `household_document_content_index`, `household_document_index_work` and `household_document_synopses`. Their five declared foreign keys stay within that group. The Telegram import intent remains with Chats: its current mapping lives in the Telegram integration, and its document identifier has no declared foreign key. Documents asks Chats for import-list data through a Contracts port.

Family supplies member and time-zone facts, and Household Assets supplies asset availability, through Contracts ports. Document access predicates use plain member identities and manager flags; no Documents query joins Family tables. `DocumentsDbContext` is registered on the connection of the core context, as for Household Assets, and the write lock enlists both contexts in one transaction. The Documents event-log participant saves the aggregate inside the event-log transaction, so a Telegram import row, the document rows and the event log commit together. Telegram reaches Documents through `IDocumentGroupSearch`, `IDocumentTelegramImports` and `IDocumentTelegramIndexing`. Knowledge version-source and removal-ledger collaboration stay behind Contracts ports or events; the absence of production registrations for them remains the section 11 gap.

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
