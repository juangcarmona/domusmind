# Platform qualification

<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Operating records exclude household content

The development checks SHALL send synthetic marker content through request and platform telemetry paths and assert that operating records contain no marker while preserving technical correlation.

<!-- pdac:cite id="QR-PLATFORM-TELEMETRY-PRIVACY" digest="sha256:739264a0b1fb8be8fc991039276ce7b0f25a9c5cb2651c66f068c3eb07ed0338" -->

### Requirement: Local model failure does not change provider

When a run may use document content, the core SHALL select a local endpoint before its first model call. A failed local call SHALL return an unavailable outcome without contacting a configured hosted endpoint.

<!-- pdac:cite id="BR-HOUSEHOLD-CONTENT-PROCESSING" digest="sha256:e4b8dd259463b3e22d475fca4b3b6b6fb073cf02ae90750278a31a6082ceca65" -->

### Requirement: A restored source stays removed

After restoring older core data, reconciliation SHALL apply later records from the separate removal ledger before Knowledge reads reopen.

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->
