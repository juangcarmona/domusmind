# Telegram household configuration

<!-- pdac-scope: none reason="Implements accepted Telegram configuration without changing the product model." -->

## Why

The accepted group channel needs a usable authenticated Settings surface before any live household proof or disclosure can be enabled. Existing control APIs must remain explicit and current-user authorized.

## What Changes

Add the Telegram Settings tab and stable authenticated entry link; individual proof, complete manager audience attestation, scoped read permission and separately enabled DailyAgenda jobs. Add read-only setup readiness and shared-resource labels for the current manager. A protected operator candidate only prefills a group identifier and supplies no consent.

## Capabilities

Existing `telegram` behavior is implemented without a spec delta. Settings remains configuration; Inbox remains the authenticated capture surface.

## Impact

Chats/Telegram application slices, thin Controllers, explicit Contracts and the existing React Settings surface. No new domain write, authentication mechanism, messenger history or Herd protocol.
