---
id: ADR-0013
title: Production OIDC and explicit application access binding
status: Accepted
date: "2026-12-16"
deciders: []
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0013: Production OIDC and explicit application access binding

Renumbered on 23 December 2026; formerly ADR-0015 (`docs/architecture/09-architecture-decisions/ADR-0015-production-oidc-and-explicit-access-binding.md`). Content unchanged.

## Status

Accepted for the implementation authorized by the owner on 2026-12-16. Supersedes ADR-0002's production local-password choice and ADR-0010's development-only BFF restriction; authentication remains separate from household identity. Runtime activation and household acceptance are separate evidence.

## Context

[FR-OIDC-SIGN-IN-AND-BOOTSTRAP](../../product/model/requirements/functional/fr-oidc-sign-in-and-bootstrap.md) and [BR-OIDC-IDENTITY-BOUND-TO-ACCESS](../../product/model/business-rules/br-oidc-identity-bound-to-access.md) require external authentication, deliberate application access and immediate session denial after disable. There is now an existing installation with real household data. Its accounts and resource grants must survive the transition.

## Decision

Use the existing ASP.NET Core OIDC handler (authorization code, confidential client, PKCE, state and nonce validation) with Secure, HttpOnly, host-only cookies. Production requires explicit OIDC configuration and an HTTPS canonical origin; there is no production password fallback. Require provider assurance `acr=2` and a maximum authentication age of 30 minutes. Provider tokens are discarded after validation; the browser receives an opaque reference to a server-held application ticket.

Keep one application instance. In-memory sessions expire after at most 30 minutes and are lost on restart. A database lookup on every authenticated request verifies enabled access and a session generation. Disable increments that generation; re-enable permits fresh sign-in and cannot resurrect an old ticket. This is intentionally simpler than adding a distributed session service.

An unbound provider identity receives a separate, five-minute pending cookie that authorizes only invitation acceptance. Binding requires an unexpired, single-use 256-bit invitation plus a matching provider-verified email. Store only its SHA-256 hash; serialize redemption against replacement/revocation with an atomic delete inside the binding transaction. Enforce unique issuer+subject in the database. Later sign-in uses that pair, regardless of subsequent provider email changes.

Restrict first setup with a private, independently generated operator token of at least 256 bits, in addition to the browser's same-origin CSRF boundary. Setup designates an email and closes initialization atomically; the matching provider-verified account can claim administration for seven days. It does not create a household. Remove the setup token from runtime after commissioning.

For an existing installation, the operator issues a private, short-lived invitation for the existing administrator's exact local user ID. This is an explicit grant, never automatic matching by email. Existing IDs and household grants stay intact. Bind only on genuine acceptance. Back up the database, provider state, configuration and Data Protection keys before cutover. Qualify against an isolated copy with background integrations disabled first.

Keep the MCP issuer and its scoped grants. Its human login and consent management use the BFF in production; the old password form and legacy MCP human cookie cannot bypass production authentication. Shared Keycloak identity grants no Herd capabilities, household membership, or Control Center owner admission.

## Consequences

A Keycloak outage prevents fresh sign-in, while existing application sessions remain usable until expiry unless disabled locally. Restart signs everyone out. Recovery requires the protected operator backup and provider recovery process. Invitation links are shared privately, carry secrets in fragments rather than server query logs, and require explicit acceptance after login. Domain names and secrets belong only in operator-owned deployment files.

Public DNS, trusted TLS, exact proxy trust, genuine owner MFA, two-app SSO and family-device acceptance remain deployment gates, not conclusions from passing source tests. Never replace the working family service with an unclaimable identity deployment.

## References

- [ASP.NET Core OIDC web authentication](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-oidc-web-authentication)
- [Keycloak OIDC interfaces](https://www.keycloak.org/securing-apps/oidc-layers)
