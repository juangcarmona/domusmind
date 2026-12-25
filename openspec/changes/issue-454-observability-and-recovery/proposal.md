# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #454 asks for platform telemetry, inference and recovery qualification. This change tests the development paths already implemented in the core and records the operator-only checks that cannot be established by a local run. The product model already owns the behavior; no new product rule is proposed.

<!-- pdac:cite id="QR-PLATFORM-TELEMETRY-PRIVACY" digest="sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338" -->

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

## Scope

- Qualify the request chain, API telemetry privacy processor and node marker checks with synthetic data.
- Qualify core model routing when a local endpoint fails while a hosted endpoint is configured.
- Qualify removal reconciliation after a local PostgreSQL restore, preserving the ledger separately.
- Record production backend, retention, custody, cold boot, off-host restore and alert checks for the operator.

No agents coordination code from open PR #487 is required.
