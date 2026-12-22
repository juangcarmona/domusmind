---
id: CHG-DOCUMENT-QUESTIONS
type: product-change
title: Answer questions about household documents
status: draft
base-revision: 'e7f70fb07949b4c3e4195138ce92a2f4245a445d'
operations:
  add:
    - UC-DOCUMENTS-ASK-QUESTION
    - FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
  modify: []
  remove: []
---

## Problem

A family member with a school lunch timetable or a wedding invitation wants to know the relevant time or place without reading the whole PDF. In the synthetic pilot, a member can upload a PDF, opt into content indexing and find passages with page links. The web search shows passages. In Telegram, explicit requests for menus, contracts, invoices and documents also return passages. A question about a wedding can miss the current keyword rule. Neither surface composes an answer from those passages. [Web search](../../../../../src/web/app/src/features/documents/DocumentContentSearchPage.tsx) · [Telegram document reader](../../../../../src/backend/DomusMind.Application/Features/Chats/Telegram/TelegramGroupDocumentAnswers.cs)

At mobile width 393 px on `e7f70fb0`, the coordinator uploaded two synthetic PDFs through the normal form and indexed their text with the local BGE profile. Four questions returned the relevant passage first, with current revision and page. A question about a gift bank account absent from the source still returned passages. The receipt records retrieval, with no generated answer or insufficient-evidence outcome.

## Intended Product Outcome

In Documents, an authorized member chooses **Preguntar**, starting from the PDF they are viewing or the library of files they may read. For an answerable question, show the answer first, followed by a citation to the exact PDF revision and page for each fact. Keep **Buscar** for locating passages and **Descargar** for opening the original.

Start with authenticated mobile web and synthetic PDFs. A later Telegram entry would require a real bot mention and an explicit document request, such as **@bot documento: ¿A qué hora empieza la ceremonia de la invitación?** This makes document questions predictably available beyond the current nouns. The whole verified audience must be able to read the evidence. A private invitation can be consulted from the web by its readers. Forwarded or ordinary group conversation creates no invocation.

## Rationale

The family needs a short, checkable answer. The current passages remain useful when a fact is ambiguous or answer generation is unavailable. Use one answer and citation policy for both surfaces. A PDF may describe a ceremony or a meal without authorizing DomusMind to schedule or change anything.

## Affected Product Areas

Household Documents, the optional Telegram document reader and the disclosed local processor. This proposal depends on the access and custody decisions in [CHG-HOUSEHOLD-DOCUMENTS](../chg-household-documents/change.md) and its review in [#246](https://github.com/juangcarmona/domusmind/pull/246). The new artifacts can be reviewed as a separate overlay against the accepted baseline. Set the bounded-context relationship to Household Documents when its definition is accepted. [The proposed architecture](../../../../architecture/09-architecture-decisions/ADR-0021-compose-answers-from-authorized-document-evidence.md) connects ADR-0017 and the existing candidate integrations.

## Open Questions

1. Confirm the web-first entry in Documents and the separate Telegram opt-in. Confirm whether a later Telegram question must name a PDF first when the available evidence is ambiguous.
2. Agree whose explicit consent authorizes sending excerpts to the approved local Herd profile. The recommendation is authorization for the document's current revision plus per-surface processing consent under the current disclosure. Search enrollment and a grant for the Agenda or Lists specialist are separate.
3. Decide what a future **Compartir con el hogar** preset means when a member joins or leaves. Today's web reader grants and the explicit Telegram roster share differ. Avoid a default that silently gives future members access, and preserve the document's own ACL when it is associated with an Asset.
4. Accept the exact evidence and response contract with Herd, including budgets, processor retention, failure semantics and the evidence quality required before a fact can be shown. The first experiment can be limited to times, dates and places.
5. Decide real-file custody separately in [#247](https://github.com/juangcarmona/domusmind/issues/247) and [#248](https://github.com/juangcarmona/domusmind/issues/248). OCR and its consent, indexing and error model need their own review.

## Product Acceptance

| Synthetic input and question | Expected result |
| --- | --- |
| Ask what time primary school goes to lunch. | **A las 13:30.** Link to the timetable's exact revision and page. A time for another group must not supply the answer. |
| Ask when and where the wedding ceremony is and when to RSVP. | **15 de mayo de 2027, a las 18:00, en Toledo. Confirmación hasta el 30 de abril.** Cite the supporting page for each fact. A different wedding or the reception must not supply ceremony details. |
| Ask for the gift bank account when the invitation contains none. Ask about a time that differs across two current, readable invitations. | Say which information could not be established. If evidence conflicts, point to the sources and ask which invitation applies. |
| Upload an image-only version of the invitation. | Keep the original downloadable and findable by title. Explain that it has no extractable text and that OCR is unavailable. |
| Revoke the reader, change the Telegram audience, withdraw the index or replace the PDF while a question is in progress. | Suppress the affected answer and citations. A previously delivered Telegram message is subject to Telegram's own retention and deletion behavior. |
| The local answer processor is down or returns unsupported evidence. | Explain that a composed answer is unavailable. Show separately authorized current passages if search succeeded. If retrieval itself is unavailable, say so and keep Documents reachable. |

## Out of Scope

OCR, external-link fetching, automatic Inbox proposals, calendar imports from answers, write access, background reading of conversations, operator-console access and promotion with real files. Telegram attachment import continues under [its own Product Change](../chg-telegram-document-import/change.md).
