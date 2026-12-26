# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist; behaviour is in the spec deltas." -->

## 1. Ledger contract and store

- [x] 1.1 Tests first: member record round trip, refusal of a lift without a member and of a member on a whole-source reason, database constraint.
- [x] 1.2 `NewRemoval` and `RemovalRecord` carry a member id; reason `lifted`; `ReadSourceAsync`; migration `AddMemberScopedRecords`.
- [x] 1.3 Knowledge ignores member-scoped records.

## 2. Documents

- [x] 2.1 Tests first: restriction survives an older snapshot, restrict then lift then restore, restrict then delete then lift, unreadable ledger, unwritable ledger, uncommitted restriction, revoked Telegram search.
- [x] 2.2 `DocumentRestrictions`, `SetDocumentReaders`, `RevokeDocumentTelegramSearch` write the ledger first.
- [x] 2.3 `DocumentRemovalState`, `DocumentRemovalReconciler` and `DocumentAccess` replay and honour the net denials.

## 3. Knowledge check

- [x] 3.1 A restricted member gets no passage through knowledge search; the source stays published for others.

## 4. Documentation and validation

- [x] 4.1 ADR-0027 amendment 1, sections 05, 06, 08 and 11.
- [x] 4.2 Build, targeted tests, ProductShape, OpenSpec, ArcShape and markdownlint checks.
