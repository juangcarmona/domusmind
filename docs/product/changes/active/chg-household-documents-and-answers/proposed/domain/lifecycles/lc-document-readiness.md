---
id: LC-DOCUMENT-READINESS
type: domain-lifecycle
title: "Document processing lifecycle"
status: draft
subject: TERM-DOCUMENT-READINESS
states:
  - id: SAVED
    title: Saved
    initial: true
  - id: PROCESSING
    title: Processing
  - id: READY
    title: Ready
  - id: PARTIAL
    title: Partly ready
  - id: UNREADABLE
    title: Could not be read
  - id: FAILED
    title: Processing failed
  - id: SUPERSEDED
    title: No longer current
    terminal: true
transitions:
  - id: START
    title: Start processing
    from: [SAVED]
    to: PROCESSING
    trigger: Processing capacity is available after the original is saved
    realized-by: [UC-DOCUMENTS-UPLOAD-AND-DESCRIBE]
  - id: COMPLETE
    title: Cover every page
    from: [PROCESSING]
    to: READY
    trigger: Every page produced usable content
  - id: COMPLETE-PARTLY
    title: Cover some pages
    from: [PROCESSING]
    to: PARTIAL
    trigger: Some pages produced usable content and others did not
    governed-by: [BR-DOCUMENT-ANSWER-EVIDENCE]
  - id: FAIL
    title: Read no page
    from: [PROCESSING]
    to: UNREADABLE
    trigger: No page produced usable content
  - id: BREAK
    title: Stop on a processing error
    from: [PROCESSING]
    to: FAILED
    trigger: Processing ends with an error that says nothing about the pages
  - id: RETRY
    title: Process again
    from: [PARTIAL, UNREADABLE, FAILED]
    to: PROCESSING
    trigger: The product retries a failure, a document manager asks to try again, or reading capability improves
  - id: SUPERSEDE
    title: Stop being current
    from: [SAVED, PROCESSING, READY, PARTIAL, UNREADABLE, FAILED]
    to: SUPERSEDED
    trigger: The file is replaced or the document is deleted
    governed-by: [BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY]
    realized-by: [UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE]
---

## Purpose

Tell a member what they can expect from a question about one version of a document.

## Invariants

The state belongs to one version. It never changes who may read the document, and the saved original can be opened in every state except No longer current.

## State Semantics

Ready means that every page can support an answer. It does not mean that every question has an answer. Partly ready lists the uncovered pages. Could not be read means that the pages gave no usable content. Failed means that the work did not finish and the pages may be fine. An outage of search or models leaves the state unchanged and pauses the work.

## Transition Semantics

Processing starts and resumes without anyone asking. Restarting the product does not lose or duplicate it. When a version stops being current, unfinished work for it is discarded and it can no longer support an answer.

## Boundaries

The synopsis has its own availability. Access restrictions and deletion follow the document's access policy and take effect at once, whatever the processing state.
