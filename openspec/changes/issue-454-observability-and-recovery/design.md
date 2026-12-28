# Design

<!-- pdac-scope: none reason="Architecture implementation notes; product behavior is cited in the spec delta." -->

The core remains the only model caller. ADR-0028 selects a local endpoint before the first call for runs that may reach documents and forbids provider fallback. The current gateway selects local endpoints only while manager selection is unavailable; the qualification checks that a failed local call cannot reach a configured hosted endpoint. See `docs/architecture/05-building-block-view/platform-target-containers.md` and ADR-0028.

The telemetry check covers the ADR-0025 request chain, API span sanitization and node records. ADR-0024 requires marker tests. `docs/architecture/08-crosscutting-concepts/README.md` describes the existing Knowledge read gate and node telemetry. The marker checks are synthetic and do not establish the behavior of an unverified external collector.

The recovery drill uses the existing Knowledge test fixture with a disposable local PostgreSQL core database and a separate removal ledger database. ADR-0027 requires ledger, core, then agents restore order. This development drill restores only Knowledge state and proves the ledger can reapply a later removal. A full core and agents restore is an operator procedure, not simulated here.

The product sets zero content occurrences in operating records but delegates retention, recovery time and backup schedule to deployment. No numeric service target or key custody method is invented here.
