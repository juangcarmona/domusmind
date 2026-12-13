# Coordinated Shepherd and DomusMind activation

This is one supervised plan owned by the coordinating operator agent across both
repositories. A prerequisite missing in DomusMind remains this agent's work; it
is not a handoff. No unrelated worker, schedule, inference server or integration
is activated. `HouseholdWrites` stays false throughout. Issue #387 closes only
after a real scoped agenda read and a real post-revocation denial.

## Observed revisions and independent review

Observed on 2026-12-13:

- Herd PR #22 head is `6da2811f9cfd7fb1df292d0c560225f6a9abb455`, reviewed and merged as `87a8ac0f8158cbc31696d5764c8edd90becd0bf1`, based on
  `c8f3f291cd9b43f3166176e3c5c396cb235d01da`. Its exact-head CI passed.
- The coordinating agent independently reviewed that implementation in a separate
  detached checkout, without launching a subagent. Solution build, all 28 focused
  connector/enrollment tests, skill integrity and whitespace checks passed. No
  blocking source finding was established. This is separate from product approval,
  native GitHub owner approval, merge and runtime qualification.
- Active Herd remains `c8f3f29`, with six agents and no DomusMind connection,
  agenda grants or delegated token file. The candidate image is not deployed. Source merge 87a8ac0 does not change this runtime observation.
- DomusMind main is `1b28677068c9a6b9b9dd4889e3c3172734002122`. Node Home runs
  `ghcr.io/juangcarmona/domusmind:0.3.0-beta.3`, image ID
  `sha256:f75c42d437629a1031cce3abdb061adc0c3596c16126a5154e116289bb127612`.
  The application publishes HTTP port 24365 on wildcard interfaces. Verified TLS
  on that port fails, and port 443 refuses connections.
- Docker inspection found no MCP/OAuth environment configuration and only the
  existing Data Protection mount. A read-only query of OpenIddict application
  metadata found zero registrations for `domusmind-herd-agent`. No household
  records, credentials or agenda payloads were queried.
- Both relevant product proposals are still draft. ADR-0013 remains Proposed.
  DomusMind's Family model has no authoritative household time-zone field.

The narrow [activation Product Change](../../product/changes/active/chg-shepherd-agenda-activation/change.md)
reuses the existing manager-controlled household settings artifacts, which already
mention timezone but retain a proposed-field caveat. It proposes two agenda-grant
artifacts and clarifies those three settings artifacts rather than introducing a
parallel connector-owned timezone. [ADR-0014](../../adr/0014-supervise-selected-child-shepherd-activation.md)
offers a limited in-process OAuth pilot decision; the broader proposal remains
unapproved. Neither document has been applied or accepted.

## One activation ledger

| Requirement | Responsible | Current evidence and remaining proof |
| --- | --- | --- |
| Exact connector review | Coordinating agent, Herd | Independent source review and 28 focused tests passed at 6da2811; re-review any corrective commit |
| CI and merge | Coordinating agent, Herd | Exact-head CI and fresh scope checks passed before merge 87a8ac0; retain its native push CI separately; canonical product apply and activation remain gated |
| HTTPS and private reachability | Coordinating agent, DomusMind | Actual listener is HTTP/wildcard; prepare private-interface TLS proxy and loopback backend; verify normal chain/host checks from Bastion and the adult device plus LAN/VPN scope |
| Persistent TLS and OAuth keys | Coordinating agent, both hosts | OAuth mounts are absent; prepare separate private persistent TLS/signing/encryption material; verify permissions, certificate validity, actual mounts, restart identity and rollback; files/templates alone are not runtime evidence |
| Issuer/resource and client | Coordinating agent, DomusMind | No registered Herd client; recommended private issuer `https://192.168.0.2/`, resource `https://192.168.0.2/mcp`; verify exact discovery, registered record, resource audience, PKCE and read scope after activation |
| Private callback | Coordinating agent, Herd | Recommended `https://192.168.0.3:17647/domusmind/callback`; implement and qualify a private one-use receiver before enrollment; the existing helper does not provide it |
| Narrow product decision | Owner, preparation by coordinating agent | Approve only adult-delegated selected-child agenda access and its in-process OAuth boundary; do not silently approve the broader MCP/write roadmap |
| Official household time zone | Owner chooses; coordinating agent implements in DomusMind | Recommend an explicit per-household DomusMind preference, initially `Europe/Madrid` only if confirmed; expose it through the authorized grant contract and bind Herd to that authority; no server/connector fallback |
| Adult consent and selected children | Authorized adult in DomusMind; coordinating agent supplies private flow | No actual consent received; authenticate and choose household/children in the private UI, never in chat; verify the resulting exact grant, expiry, member set and read-only scope |
| Deployed Herd revision | Coordinating agent, Herd | Record merged source/tree, immutable image, host package hashes, actual running containers and restored six-agent health; merge is not deployment |
| Real agenda read | Coordinating agent, supervised | After all gates, one question and an explicit household-local date; compare authenticated tool evidence and authorized member coverage with the private result; synthetic results cannot satisfy this row |
| Real revocation | Adult revokes in DomusMind; coordinating agent verifies | Fresh read must return no family payload, and an old request key must not replay prior evidence; retain the grant revoked unless the adult explicitly consents again |

## Technical preparation and staged deployment

The [private overlay](../../../deploy/shepherd-agenda/compose.private.yml) and
[proxy configuration](../../../deploy/shepherd-agenda/Caddyfile) are reviewable
preparation, not activation. Use the existing operator-owned Compose project;
do not bring up the repository's unrelated Ollama services. The observed Docker
host gateway is `172.19.0.1`; recheck it before setting the exact trusted proxy.
Only the selected LAN interface and explicit LAN/VPN source ranges are admitted.
Disable automatic listeners and automatic certificate issuance. Proxy logs must
not retain OAuth query strings or household identifiers.

Use a private CA or an already verified private certificate authority. Keep TLS
keys separate from OAuth signing/encryption keys and persist them outside writable
container layers. Prepare trust for the gateway and the adult's device before
opening authorization. Never send a password, token, private key, household ID,
member selection, callback code or family event through chat or public evidence.

Before promotion, preserve image IDs, the existing service and Compose files,
private runtime/catalog/definitions, a consistent stopped-gateway state backup,
database recovery material, persistent keys and volumes. Validate rendered
configuration privately without printing secret-bearing Compose output. Verify
`HouseholdWrites=false` in effective runtime settings and negative authorization
checks, not just in this overlay.

The narrow product/time-zone decision controls the remaining product-dependent
code. The coordinating agent prepares corrections in the owning repository,
checks them and presents any required owner decision once. Adult consent supplies
the actual selected children; no connector-side guess substitutes for it.

## Reversal and evidence separation

Before any authorized production replacement, establish the exact compatible
source/image/configuration/database/key recovery point. Do not remove named volumes
or replay uncertain work. Restore the previous application, proxy, private runtime
and compatible keys/settings while idle if activation fails. Preserve audit and
rotation evidence. Rolling back Herd cannot revoke a DomusMind grant: the adult
must revoke it through DomusMind and a fresh denial must be demonstrated.

Maintain distinct evidence for review, CI, merge, deployed revision, TLS/private
reachability, certificate restart persistence, registered OAuth metadata, product
decision, official zone, adult consent, real read and real revocation. No table row
becomes satisfied merely because a template exists or a synthetic test passes.

## Preparation evidence retained privately

The Caddy image is pinned to the registry-verified Linux amd64 digest, and its
actual binary validated the reviewed configuration using the staged IP-SAN TLS
certificate and key. Separate TLS and OAuth signing/encryption certificate files
were generated with private permissions; IP and PFX checks passed. The Node Home
Compose 5.5.0 binary validated the rendered overlay against the actual existing
operator Compose project. No service, trust store, client registration, token,
consent or household setting was changed. No live TLS or certificate restart
persistence is claimed from those checks.

Product/architecture checks and all 1,145 existing citations passed before the
narrow proposal was added. The final narrow Product Change validates with zero
errors and four existing provenance warnings. Its six digest-pinned impact
acknowledgements are proposed for owner review, not owner-approved exemptions;
the native CLI calculated their digests from the exact staged future model.
