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

In Documents, a member chooses **Preguntar** to ask across the authorized, indexed household library. They can narrow the question to the PDF they are viewing. Show a short answer first, followed by a citation to the exact PDF revision and page for each fact. Keep **Buscar** for locating passages and **Descargar** for opening the original.

Explain beside **Preguntar** which sources can be consulted and that the question and relevant excerpts are processed locally. When the local policy and current access allow the read, submitting the question from an authenticated session authorizes that attempt. The member can proceed directly, without choosing a provider, confirming again or granting document-by-document processing permissions. A question cannot extend a reader's scope. If local processing is unavailable, state that and offer authorized search where available. Processing stays local.

In Settings → Telegram, a household manager reviews local processing and enables document answers once for the verified group. The same card lets a manager disable them. A member can then mention the bot in an explicit document request, such as **@bot documento: ¿A qué hora empieza la ceremonia de la invitación?** The group can search across the indexed documents explicitly shared with its current audience without naming a file. A new pairing or a change to the verified audience requires fresh approval. Follow the existing rules for changes to the revision, share or disclosure. A privately shared invitation remains available to its authorized web readers. Forwarded or ordinary group conversation creates no invocation. Existing narrower grants keep their original capabilities.

## First experiment

Use authenticated web with synthetic PDFs. A selected PDF can bound the first evaluation. Test extraction of a date, time or place and render a short answer with a verifiable citation. The experiment also needs a case with no supporting fact. Ranked passages are search evidence. The answer must state the supported fact or report insufficient information. Before accepting library-wide questions, qualify retrieval, source ambiguity and permission changes across multiple documents. Group delivery has its own acceptance.

## Rationale

The family needs a short, checkable answer. The current passages remain useful when a fact is ambiguous or answer generation is unavailable. Use one answer and citation policy for both surfaces. A PDF may describe a ceremony or a meal without authorizing DomusMind to schedule or change anything.

## Affected Product Areas

Household Documents, the optional Telegram document reader and the disclosed local processor. This proposal depends on the access and custody decisions in [CHG-HOUSEHOLD-DOCUMENTS](../chg-household-documents/change.md) and its review in [#246](https://github.com/juangcarmona/domusmind/pull/246). The new artifacts can be reviewed as a separate overlay against the accepted baseline. Set the bounded-context relationship to Household Documents when its definition is accepted. [The proposed architecture](../../../../architecture/09-architecture-decisions/ADR-0021-compose-answers-from-authorized-document-evidence.md) connects ADR-0017 and the existing candidate integrations.

## Open Questions

1. Confirm the wording and placement of the web explanation. Confirm how the manager reviews the durable group capability and what happens when its disclosure or audience changes.
2. Decide the semantics of a future **Compartir con el hogar** preset when a member joins or leaves. Today's web reader grants and the explicit Telegram roster share differ. Asset associations preserve the document's own access rules.
3. Accept the evidence and response contract with Herd, including budgets, retention, failure semantics and the evidence required before a fact can be shown.
4. Decide real-file custody in [#247](https://github.com/juangcarmona/domusmind/issues/247) and [#248](https://github.com/juangcarmona/domusmind/issues/248). Review the [proposed ingestion increment](../chg-household-documents/change.md#next-ingestion-increment) for local OCR, layout and bounded processing. Document answers consume coverage and typed failure separately from retrieval readiness.

## Product Acceptance

| Synthetic input and question | Expected result |
| --- | --- |
| From the authorized library, with no PDF selected, ask what time primary school goes to lunch. | **A las 13:30.** Link to the timetable's exact revision and page. A time for another group must not supply the answer. |
| Ask when and where the wedding ceremony is and when to RSVP. | **15 de mayo de 2027, a las 18:00, en Toledo. Confirmación hasta el 30 de abril.** Cite the supporting page for each fact. A different wedding or the reception must not supply ceremony details. |
| Ask for the gift bank account when the invitation contains none. Ask about a time that differs across two current, readable invitations. | Say which information could not be established. If evidence conflicts, point to the sources and ask which invitation applies. |
| Upload an image-only version of the invitation. | Keep the original downloadable and findable by title. Explain that it has no extractable text and that OCR is unavailable. |
| In web, submit one question after seeing the local processing explanation. Then ask in an enabled test group without naming a PDF. | Web starts one attempt without another confirmation. The group receives evidence only from indexed revisions shared with every current recipient. An Agenda-only or Lists-only grant cannot activate these document questions. |
| Revoke the reader, change the Telegram audience, withdraw the index or replace the PDF while a question is in progress. | Suppress the affected answer and citations. A previously delivered Telegram message is subject to Telegram's own retention and deletion behavior. |
| The local answer processor is down or returns unsupported evidence. | Explain that a composed answer is unavailable. Show separately authorized current passages if search succeeded. If retrieval itself is unavailable, say so and keep Documents reachable. |
| No current passages can answer while an eligible file is still indexing or its index has failed. | Disclose the indexing state for the authorized scope without naming unavailable files. Keep the original accessible under its current permissions. |
| A school menu has both readable and image-only pages. | Cite the named diet, day and dish only when the current evidence establishes their relationship. Describe what was planned. If coverage is incomplete, report that gap when a fact cannot be grounded. |

## Out of Scope

OCR, external-link fetching, automatic Inbox proposals, calendar imports from answers, write access, background reading of conversations, operator-console access and promotion with real files. Telegram attachment import continues under [its own Product Change](../chg-telegram-document-import/change.md).
