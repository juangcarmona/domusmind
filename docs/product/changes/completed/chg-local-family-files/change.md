---
id: CHG-LOCAL-FAMILY-FILES
type: product-change
title: 'Manage family files on the local filesystem'
status: applied
base-revision: 'dd97a0374d68a38250e971d4d382d965d7667d3a'
operations:
  add: []
  modify:
    - BC-HOUSEHOLD-DOCUMENTS
    - BR-DOCUMENT-FILE-CHANGES-CONFIRMED
    - BR-DOCUMENT-SAVE-FROM-GROUP
    - BR-DOCUMENT-WHO-MAY-ASK
    - CON-PRODUCT-CURRENT-SCOPE
    - FR-DOCUMENTS-KNOW-FOLDERS
    - FR-DOCUMENTS-ONE-ACCOUNT
    - FR-DOCUMENTS-ORGANIZE-ON-REQUEST
    - FR-DOCUMENTS-SCREEN
    - FR-TELEGRAM-IMPORT-DOCUMENT
    - JRN-FAMILY-ASK-THE-PAPERWORK
    - QR-DOCUMENTS-FILE-SAFETY
    - QR-DOCUMENTS-RECOVERY
    - SB-DOCUMENT-ANSWER-CITES-PAGE
    - SB-DOCUMENT-ANSWER-WITHHELD
    - SB-DOCUMENT-FROM-GROUP-NOT-SAVED
    - SB-DOCUMENT-SHARED-WITH-TWO
    - TERM-DOCUMENT
    - TERM-DOCUMENT-READINESS
    - TERM-EVIDENCE-CITATION
    - TERM-HOUSEHOLD-FILES
    - UC-DOCUMENTS-ASK-QUESTION
    - UC-DOCUMENTS-CHOOSE-FOLDERS
    - UC-TELEGRAM-IMPORT-DOCUMENT
  remove: []
unaffected:
  - id: BR-DOCUMENT-ANSWER-EVIDENCE
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: applies-to
    digest: sha256:0cc9b2ce43d35e4350371e59de48969a76b72a33ea28c8d8b5cbff4f87b31dc4
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: Answers still cite the specific revision and place that supports the stated fact.
  - id: BR-DOCUMENT-DATES-PROPOSED
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: applies-to
    digest: sha256:a8e24d2f95b6269c6540c82c5dd4542a3243ace2dac4be7a97e975f9119166b0
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: A date in a document still becomes a household action only after the member accepts it.
  - id: BR-DOCUMENT-DESCRIBED
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: applies-to
    digest: sha256:aecbeb519fb9cf7cc5ad54f440f1885ab8d344442eda28ae77aa04e31941c791
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: Document descriptions still record subject, evidence and readiness.
  - id: BR-DOCUMENT-FOLLOWS-ITS-FILE
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: applies-to
    digest: sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: Permission loss, removal and revision changes still invalidate derived content.
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:a0d33bd4c999af299bd54a2f0e93693ed91c31a95278c5f3dac713b221bab11f
    reason: The document scope follows the existing household outcomes and locates originals in the configured filesystem.
  - id: QR-DOCUMENT-ANSWER-QUALITY
    cause: UC-DOCUMENTS-ASK-QUESTION
    relationship: applies-to
    digest: sha256:2281e8181bbb3e5478ee1a4c84941993ce419df07179df503e0b09246ca81457
    cause-digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    reason: The answer-quality examples still check faithful retrieval and citation, independent of file placement.
  - id: TERM-DOCUMENT-DESCRIPTION
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: defined-in
    digest: sha256:57ae8841a76e8238d50e14f3510acdd94880e3ed64f5c151c885dbf105f37cd8
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: A document description still identifies and summarizes the referenced file.
  - id: TERM-KNOWN-FOLDER
    cause: BC-HOUSEHOLD-DOCUMENTS
    relationship: defined-in
    digest: sha256:99117b802f3758ebc67b32e38dcf1b2a7b97a24de55650d9a8ea45f5819abfa1
    cause-digest: sha256:395583149e6ee3081b35d7b479f34b58a50a848823531323797a78651c3324b6
    reason: A known folder still names a folder admitted for document processing.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: BR-DOCUMENT-WHO-MAY-ASK
    relationship: derived-from
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:6537e18bd6d475fc4e7d33f18452678b78e332e1052a3d13137a2cd2f2cdf50d
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: UC-DOCUMENTS-ASK-QUESTION
    relationship: derived-from
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: FR-DOCUMENTS-FIND-BY-SUBJECT
    cause: UC-DOCUMENTS-ASK-QUESTION
    relationship: derived-from
    digest: sha256:12cb2ea71141b942b84c8bc03d183f91e6c39d21b785fe7bd27611d1df0e280a
    cause-digest: sha256:a94fbf6070cce60fa1bff72b7cbfe137bd3a585f88ba63ee2c976f74959ee35c
    reason: Subject search still returns only documents available to the member.
  - id: BR-DOCUMENT-DATES-PROPOSED
    cause: TERM-DOCUMENT
    relationship: uses-terms
    digest: sha256:a8e24d2f95b6269c6540c82c5dd4542a3243ace2dac4be7a97e975f9119166b0
    cause-digest: sha256:7947616e6158a5a2c6026d81bfbb1637e313fffb2fefe24f7e748d94fb56dac7
    reason: A date in a document still becomes a household action only after the member accepts it.
  - id: BR-DOCUMENT-FOLLOWS-ITS-FILE
    cause: TERM-DOCUMENT
    relationship: uses-terms
    digest: sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8
    cause-digest: sha256:7947616e6158a5a2c6026d81bfbb1637e313fffb2fefe24f7e748d94fb56dac7
    reason: Permission loss, removal and revision changes still invalidate derived content.
  - id: TERM-DOCUMENT-DESCRIPTION
    cause: TERM-DOCUMENT
    relationship: uses-terms
    digest: sha256:57ae8841a76e8238d50e14f3510acdd94880e3ed64f5c151c885dbf105f37cd8
    cause-digest: sha256:7947616e6158a5a2c6026d81bfbb1637e313fffb2fefe24f7e748d94fb56dac7
    reason: A document description still identifies and summarizes the referenced file.
  - id: BR-DOCUMENT-ANSWER-EVIDENCE
    cause: TERM-DOCUMENT-READINESS
    relationship: uses-terms
    digest: sha256:0cc9b2ce43d35e4350371e59de48969a76b72a33ea28c8d8b5cbff4f87b31dc4
    cause-digest: sha256:012dede3934a56a1c91c54de169b077be08b9855c1fc4311c5a8eb6f1f4a511e
    reason: Answers still cite the specific revision and place that supports the stated fact.
  - id: BR-DOCUMENT-FOLLOWS-ITS-FILE
    cause: TERM-DOCUMENT-READINESS
    relationship: uses-terms
    digest: sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8
    cause-digest: sha256:012dede3934a56a1c91c54de169b077be08b9855c1fc4311c5a8eb6f1f4a511e
    reason: Permission loss, removal and revision changes still invalidate derived content.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: TERM-DOCUMENT-READINESS
    relationship: uses-terms
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:012dede3934a56a1c91c54de169b077be08b9855c1fc4311c5a8eb6f1f4a511e
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: BR-DOCUMENT-ANSWER-EVIDENCE
    cause: TERM-EVIDENCE-CITATION
    relationship: uses-terms
    digest: sha256:0cc9b2ce43d35e4350371e59de48969a76b72a33ea28c8d8b5cbff4f87b31dc4
    cause-digest: sha256:9a89af328a6ea38c21166af5ceffb6c3d2dca6d744508ecf1b6ade9a53c9cc52
    reason: Answers still cite the specific revision and place that supports the stated fact.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: TERM-EVIDENCE-CITATION
    relationship: uses-terms
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:9a89af328a6ea38c21166af5ceffb6c3d2dca6d744508ecf1b6ade9a53c9cc52
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: TERM-KNOWN-FOLDER
    cause: TERM-HOUSEHOLD-FILES
    relationship: uses-terms
    digest: sha256:99117b802f3758ebc67b32e38dcf1b2a7b97a24de55650d9a8ea45f5819abfa1
    cause-digest: sha256:e81f96a900f5c1b949e00519dd41c15c42f07841a96521189d04bef44a657628
    reason: A known folder still names a folder admitted for document processing.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: SB-DOCUMENT-ANSWER-CITES-PAGE
    relationship: verification[].scenario-ref
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:fef2e6c18a7aa3ae388088163fa573394e838341964257a2b02ae04f7cb1a417
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: SB-DOCUMENT-ANSWER-WITHHELD
    relationship: verification[].scenario-ref
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:63dfe0d148ad04205c38c86c98ab9eb03eac3fa3962d7cff88a54c06248435bb
    reason: Answers still cite evidence and require current document access for the questioner and audience.
  - id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
    cause: SB-DOCUMENT-SHARED-WITH-TWO
    relationship: verification[].scenario-ref
    digest: sha256:563303d04731fe5696cc088a058555da3921fdfe9a836a74d2c0468b3eb97aa3
    cause-digest: sha256:ce17f33e68c97fee69a4b0b9bf3ae42fca0f48511f4aa4977301cb4ade16558c
    reason: Answers still cite evidence and require current document access for the questioner and audience.
---

## Problem

The current model assumes a separate file service. The owner selected storage on the operating system filesystem.

## Intended Product Outcome

DomusMind owns the identity and access policy of managed documents. It keeps file bytes under one configured root and creates the common, input, output and personal directories on the intended filesystem. Personal directory names follow the linked member identity and display name.

## Rationale

The family can keep its originals on an operator-managed disk and grow storage without adding another service.

## Affected Product Areas

Household files, Documents permissions and evidence, member folders and recovery.

## Open Questions

Later changes will define general file administration and what to import from operator-controlled folders.

## Product Acceptance

The application provisions the four directories, preserves files when a member is renamed, and leaves files unavailable when the configured filesystem is missing. Document downloads and citations use stable identities. Versioned off-host copies are part of the separate recovery qualification.

## Out of Scope

A general-purpose file manager, new media features and arbitrary automatic intake from personal folders.
