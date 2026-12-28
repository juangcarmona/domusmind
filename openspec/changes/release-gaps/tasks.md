# Tasks

<!-- pdac-scope: none reason="Procedural implementation checklist; behaviour is in the spec deltas." -->

## 1. Documents and the removal ledger

- [x] 1.1 Tests first: ledger written before deletion, refused when unwritable, older restore stays removed, unknown document, closed reads, record while running.
- [x] 1.2 `DeleteDocument` writes `IRemovalLedger` first.
- [x] 1.3 `DocumentRemovalState`, `DocumentRemovalReconciler`, `DocumentRemovalGuard`; `DocumentAccess.Active` honours them.
- [x] 1.4 `DeferredObligationTests` lists Documents with `IDocumentReadGate`.

## 2. Forwarded-header trust

- [x] 2.1 Fixed gateway and agents host address in Compose; trust those addresses, not the subnet.
- [x] 2.2 Release smoke: a throwaway container is refused.

## 3. Documentation and validation

- [x] 3.1 Sections 05, 07, 08 and 11, `docs/devops.md`, `deploy/README.md`, `.env.example`.
- [x] 3.2 `evidence.md`; build, targeted tests, release smoke, ProductShape, OpenSpec, ArcShape and markdownlint checks.
