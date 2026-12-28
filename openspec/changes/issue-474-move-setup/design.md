# Design

<!-- pdac-scope: none reason="Architecture move with unchanged product behavior." -->

The API composes the Setup module. Each use case file holds its Minimal API endpoint and internal request and handler. The existing HTTP request and response models move into `DomusMind.Modules.Setup.Contracts`; their JSON shape stays the same. Auth uses `ISystemInitializationState` from `DomusMind.Modules.Setup.Contracts`. The Setup DbContext owns only the `setup` schema and migrates after the core DbContext. The core model removes the sentinel through a no-op migration; the module migration uses `ALTER TABLE public.system_initialization SET SCHEMA setup`. Rollback moves the table back before the previous build is deployed.
