# Operational design

<!-- pdac-scope: none reason="Installation and evidence mechanics for accepted deployment and privacy controls." -->

An additive app-service overlay preserves the existing Compose base and Data Protection mount. Exact reviewed image digest/revision, read-only protected token mount, explicit activation, fixed application link, zero core/minidumps and equal memory/memory-plus-swap bounds are checked without printing resolved secrets. Docker Compose may omit explicitly false/zero fields in its normalized JSON; the checker handles that representation and runtime inspection independently verifies effective limits.

Stage current configuration/database/keys backup, restore it into an internal-network disposable clone with Telegram disabled, compare retained source data and provider configuration, then replace only the application service. Retain prior image/configuration for bounded rollback. Do not copy Herd configuration, run a second poller, drop queues, forge identity or create household grants through operator access.

Node-home installation, fresh polling metadata, source checks and human/device acceptance remain distinct receipts. A missing administrator capability, own proof or manager grant is an honest runtime gate.
