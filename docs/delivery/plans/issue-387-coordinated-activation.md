# Coordinated Shepherd and DomusMind activation

This is one supervised plan owned by the coordinating operator agent across both
repositories. A prerequisite missing in DomusMind remains this agent's work; it
is not a handoff. No unrelated worker, schedule, inference server or integration
is activated. `HouseholdWrites` stays false throughout. Issue #387 closes only
after a real scoped agenda read and a real post-revocation denial.

## Observed revisions and review evidence

### Production BFF compatibility correction on 2026-12-21

The current installation uses the production OIDC BFF and the application origin's
strict host boundary. Enabling the previously prepared private issuer alone would
leave its delegated routes unavailable. The grant-management page also checked the
retired MCP human-login cookie instead of the current BFF session.

The correction retains the application origin and admits only the exact configured
private IPv4 HTTPS issuer's delegated OAuth, discovery, MCP and OIDC callback paths.
It applies only to the Herd-only pilot with household writes disabled and an exact
resource binding. The private authority cannot serve household REST APIs or normal
application pages. Grant management now uses the same current-principal selection
as consent and revocation. Regression fixtures demonstrate that the previous code
redirected a valid BFF session and accepted a legacy cookie in its place.

Prepare the matching image and preserve the existing application, database, keys,
proxy and identity-client configuration. The private proxy must restrict source
networks, preserve the fixed authority and suppress request logging. Block the
delegated routes on the public frontend and register the exact additional private
OIDC callback while retaining the existing application callback. Verify both login
routes, authorization-server and protected-resource discovery, normal certificate validation, registered client metadata and restart
persistence before opening Herd's bounded private enrollment window. Use an
unoccupied Herd callback port; animal allocation may have consumed an earlier one.

This source correction and inactive configuration preparation do not establish
deployment, independent review, device trust, adult consent, an agenda read or
revocation. The acceptance gates below still apply, and issue #387 stays open.

### Corrective source acceptance on 2026-12-16

Independent reviewer `review_shepherd_domus_merge` completed re-review of Herd
`90d7b8b0effe704ef6279311dcd57553da735b9c` and DomusMind
`7cc840d6d824eaeebfbb192fe32b252a8a367b8b`. Both source-review dispositions
are ready, with the original findings retained below. The reviewer reran Herd's
real gateway regression methods and all 45 focused DomusMind API/MCP tests;
all passed with no failures or skips. This acceptance is technical source review,
not human owner approval, deployment or provider qualification.

The implementation coordinator published the historical technical reports as
GitHub COMMENT reviews, attributed to the independent agent: Herd #22 review
`6362825453` at `6da2811f`, and DomusMind #390 review `6362835308` at `5e711f1f`.
The accepted Herd correction is recorded in #43 review `6362850649` at `90d7b8b`.
All five protected checks passed for the reviewed source `7cc840d6` (the unchanged
public-site check was legitimately skipped). The backend run
[49685063878](https://github.com/juangcarmona/domusmind/actions/runs/49685063878)
executed 1,102 tests: 122 API, 554 application, 250 domain and 176 infrastructure,
with zero failures or skips. The additional browser-journey job was still in
progress at this checkpoint. Local foundation, architecture and product checks
also passed; product citation verification retained five existing stale citations.

The final documentation revision still requires the same reviewer's reaffirmation
and current-head CI before merge, including completion of the browser journey.
The checked implementation task does not satisfy any supervised activation task;
all activation tasks below remain incomplete.

### Independent review and corrections on 2026-12-16

The owner authorized one independent reviewer, `review_shepherd_domus_merge`, for
this integration. The reviewer first completed a retrospective review of Herd
PR #22 at `6da2811f9cfd7fb1df292d0c560225f6a9abb455` against
`c8f3f291cd9b43f3166176e3c5c396cb235d01da`. Its complete gate passed, but
additional fixtures exposed a midnight DST boundary defect and an interoperability
gap for native all-day ranges. This review cannot retroactively satisfy the
missing independent review before that historical merge.

The reviewer then inspected DomusMind PR #390 at
`5e711f1f7109a7396e4c7dba8f49791736828d72` against
`95e04978d26fb4130a2948e46e80a8f9d626ad00`. All 38 focused tests passed, but
three independently reproduced findings required corrections: invalid or repeated
midnight boundaries, a selected member's current child role not being rechecked
by the directory, and native inclusive all-day ranges losing their final day.
The correction resolves calendar boundaries to their first existing instant,
rechecks child roles before exposing metadata, and normalizes native all-day ends
to the delegated contract's exclusive boundary. End boundaries may cross a skipped
calendar date; a nonexistent requested start date remains unavailable. Imported provider boundaries and
rejection of ambiguous individual event times are preserved.

Each regression failed against the corresponding unfixed behavior. The corrected
source passes 45 focused API/MCP tests with no failures or skips. Herd's boundary
correction is tracked in [Herd #43](https://github.com/juangcarmona/herd/pull/43).
The same reviewer must inspect the corrections, and CI must pass on the final
commit before merge. The previous `5e711f1f` CI passed all 1,095 backend tests;
that result does not certify the corrected revision.

No DomusMind grant was activated or real agenda read performed. The recorded live
Herd revision remains `ace38752ae9d0895206370554c0a9707e7a6a6f7`;
DomusMind's last inspected deployed source remains `95e04978`. HouseholdWrites
stays disabled, and issue #387 stays open pending real reading and revocation.

### Merge review on 2026-12-15

Herd PR #41 is merged and locally deployed as
`ace38752ae9d0895206370554c0a9707e7a6a6f7`, with seven healthy agents and a real
Owl-to-Shepherd Home Assistant catalog/state read after provider authorization.
Those results establish Home Assistant access, not DomusMind enrollment.

The merge review reproduced a delegated agenda defect: selecting a household-local
day used the legacy query's UTC date window, omitting a local midnight appointment
and returning one from the following local day. The correction fetches adjacent
UTC dates only for this delegated projection, then filters against the exact
household-local window. Historical native point events are filtered before DST
conversion. The regression failed before the fix; 38 focused API/MCP tests pass
with the fix, including DST and negative-offset boundaries. Current-head CI must
be repeated on the corrective commit.

Independent review remains required. The earlier coordinator review in a separate
checkout was incorrectly described as independent; that wording is corrected
below. Neither a separate checkout nor passing tests establishes reviewer
independence. No independent review submission is currently recorded on Herd #22
or DomusMind #390. No source was deployed or grant activated by this review.

### Recheck on 2026-12-15

The coordinator rechecked both running services. Node Home now runs source
`95e04978d26fb4130a2948e46e80a8f9d626ad00`, image
`sha256:71941dc7861da2e1ca84b9737486afeb678419aaadae91d354d7c0ecd1c20c9e`.
Its container has no explicit MCP/OAuth environment settings or OAuth certificate
mounts. Herd runs `d5d55282fb93c860ede67f765abcfbc8b7ee2726` with seven agents
and no DomusMind connection. Herd PR #40 corrects source-readiness reporting; it
does not establish an agenda grant or reading. This checkpoint supersedes the
older runtime identities below.

DomusMind PR #390 includes the latest main without rewriting its existing commits.
The private TLS and separate signing/encryption material have been prepared outside
Git on persistent operator directories. Certificate chains and IP identities were
verified, file permissions are private, and Compose configuration was validated
with the actual base and Telegram overlay while preserving their deployment inputs.
The pinned Caddy Linux/amd64 manifest was verified against the registry. None of
these preparation checks proves an active listener, installed certificate mount,
restart persistence, device trust or provider consent. No service or database was
changed during preparation. The staged overlay sets HouseholdWrites false; its
effective value must be verified during activation.

The old proposed callback port `17647` is occupied by Owl. The prepared callback is
`https://192.168.0.3:17648/domusmind/callback`; port `17648` was free at inspection.
The registered OAuth client must use that exact URI after review. Trust on the
adult's device, actual HTTPS reachability, registered client metadata, the persisted
household timezone, consent, selected children, a real agenda read and real
revocation remain unverified. Issue #387 remains open. The coordinating agent owns
the remaining technical activation and recovery work across both repositories.

### Earlier checkpoint

Observed on 2026-12-13:

- Herd PR #22 head is `6da2811f9cfd7fb1df292d0c560225f6a9abb455`, reviewed and merged as `87a8ac0f8158cbc31696d5764c8edd90becd0bf1`, based on
  `c8f3f291cd9b43f3166176e3c5c396cb235d01da`. Its exact-head CI passed.
- The coordinating agent reviewed that implementation in a separate detached
  checkout, without launching a subagent. This was coordinator review, not
  evidence of an independent review. Solution build, all 28 focused
  connector/enrollment tests, skill integrity and whitespace checks passed. No
  blocking source finding was established. This is separate from product approval,
  native GitHub owner approval, merge and runtime qualification.
- Herd was initially still on `c8f3f29`. The reviewed merge `87a8ac0` is now
  deployed from an isolated checkout with all six agents ready. Actual gateway
  assembly metadata, package hash and every running immutable image were checked;
  the deployment row below contains the identities. It has no DomusMind connection,
  agenda grants or delegated token. The inference PID is unchanged.
- DomusMind main is `1b28677068c9a6b9b9dd4889e3c3172734002122`. Node Home runs
  `ghcr.io/juangcarmona/domusmind:0.3.0-beta.3`, image ID
  `sha256:f75c42d437629a1031cce3abdb061adc0c3596c16126a5154e116289bb127612`.
  The application publishes HTTP port 24365 on wildcard interfaces. Verified TLS
  on that port fails, and port 443 refuses connections.
- Docker inspection found no MCP/OAuth environment configuration and only the
  existing Data Protection mount. A read-only query of OpenIddict application
  metadata found zero registrations for `domusmind-herd-agent`. No household
  records, credentials or agenda payloads were queried.
- At initial inspection both proposals were draft and Family lacked a persisted
  timezone. The owner approved the narrow contracts and Europe/Madrid on 2026-12-13;
  both Product Changes have now been applied in review branches. ADR-0014 is accepted.
  ADR-0013 and the broader MCP/write roadmap remain proposed.

The owner approved and authorized native application of the narrow
[Product Change](../../product/changes/completed/chg-shepherd-agenda-activation/change.md)
on 2026-12-13, including its six unaffected-impact judgments and Europe/Madrid.
[ADR-0014](../../architecture/09-architecture-decisions/ADR-0012-supervise-selected-child-shepherd-activation.md) records
the accepted limited in-process OAuth pilot. This decision supplies no adult
consent, selected children, deployed revision or live acceptance.

## One activation ledger

| Requirement | Responsible | Current evidence and remaining proof |
| --- | --- | --- |
| Exact connector review | Coordinating agent and independent reviewer, both repositories | Retrospective exact-head Herd #22 review found two defects; Herd 90d7b8b and DomusMind 7cc840d6 corrective source re-reviews are ready. Historical and corrective evidence remain separate; final documentation and CI gates apply before merge |
| CI and merge | Coordinating agent, both repositories | Required checks must pass on final PR heads; retain actual merge revisions and their native push CI separately. Both narrow product contracts are applied; merge does not activate the integration |
| HTTPS and private reachability | Coordinating agent, DomusMind | Actual listener is HTTP/wildcard; prepare private-interface TLS proxy and loopback backend; verify normal chain/host checks from Bastion and the adult device plus LAN/VPN scope |
| Persistent TLS and OAuth keys | Coordinating agent, both hosts | OAuth mounts are absent; prepare separate private persistent TLS/signing/encryption material; verify permissions, certificate validity, actual mounts, restart identity and rollback; files/templates alone are not runtime evidence |
| Issuer/resource and client | Coordinating agent, DomusMind | No registered Herd client; recommended private issuer `https://192.168.0.2/`, resource `https://192.168.0.2/mcp`; verify exact discovery, registered record, resource audience, PKCE and read scope after activation |
| Private callback | Coordinating agent, Herd | Prepared `https://192.168.0.3:17648/domusmind/callback`; the former proposed port 17647 is now Owl's listener. The bounded one-use TLS receiver is qualified against owned TLS fixtures; actual listener/device trust remain unverified |
| Narrow product decision | Owner, preparation by coordinating agent | Approved by Juan on 2026-12-13: selected-child reads and limited in-process OAuth; native apply completed in both review branches; broader MCP/write scope remains unapproved |
| Official household time zone | Owner chooses; coordinating agent implements in DomusMind | Owner confirmed `Europe/Madrid`; persisted nullable manager-controlled Family.TimeZoneId, settings UI/API and grant/MCP projection prepared; the actual household value is not yet configured or verified |
| Adult consent and selected children | Authorized adult in DomusMind; coordinating agent supplies private flow | No actual consent received; new private flow resolves the authenticated adult's household and obtains selected children only after consent; bearer-authenticated exact-grant metadata replaces browser JSON export; real grant/expiry/member set still require proof |
| Deployed Herd revision | Coordinating agent, Herd | Last verified live revision ace38752ae9d0895206370554c0a9707e7a6a6f7; seven agent images sha256:1ac8e532a5d9539803d8cb2f22980fe745c63d1d94470aba758fa63b5791f75f and gateway assembly identity were checked. Home Assistant access is qualified separately; no DomusMind connection/token or deployment of the new corrections is claimed |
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

The personal product/time-zone decision is complete. Corrections remain in their
owning review branches: DomusMind persists the official IANA setting and exposes
only current named-grant metadata; Herd checks the live source authority on every
read and stages credentials through a private, five-minute one-use TLS callback.
The helper never promotes a candidate runtime. The adult can inspect and revoke
access at `/oauth/grants`; no identifiers or exports are required through chat.

Do not promote these corrective commits without independent review and current-head
CI. The coordinator authored the corrections; self-review is not independent
acceptance. The owner authorized one independent integration reviewer on
2026-12-16; that limited authorization does not activate unrelated agents or workers.
Adult consent and selected children remain private application actions.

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
acknowledgements were explicitly included in the owner-approved narrow change;
the native CLI calculated their digests from the exact staged future model.


## Corrective rollout and rollback procedure

1. Bind independent review and current-head CI to the exact corrective PRs in both
   repositories. Verify merge commits and their own main-branch CI before promotion.
2. Before replacing DomusMind, back up PostgreSQL consistently with the existing
   operator credentials on Node Home (private file, no secret output), the actual
   Compose/.env files, image digest, Data Protection and separate OAuth/TLS keys.
   Record checksums and test that the backup can be restored to an isolated database.
3. Build/pull only the reviewed immutable application image. The additive nullable
   `families.time_zone_id` migration has no household-specific default or data write.
   Start only `domusmind` and the private TLS proxy in the existing Compose project;
   never start unrelated repository services. Recheck the trusted Docker gateway IP.
4. Verify backend loopback publication, exact private TLS listener/CIDR refusal,
   normal chain/IP validation, discovery issuer/resource, registered client and
   PKCE permissions, effective HouseholdWrites=false, separate certificate mounts,
   and unchanged certificate fingerprints after a controlled application restart.
5. Qualify and stage the corresponding Herd host package/image with all seven existing
   animals preserved. While idle, retain the previous image/config/catalog/package
   and control-state recovery point. Verify actual assembly revision, immutable
   image IDs and health after promotion; source checkout alone is insufficient.
6. Configure Europe/Madrid through the manager-authorized private household settings
   UI. Open the bounded private callback only when the adult is ready, using verified
   private trust. The adult signs into DomusMind and explicitly selects children.
   Verify the current grant and actual official zone before applying the candidate
   runtime and its two exact independent read grants.
7. Complete the bounded real read and actual adult revocation/fresh denial described
   in the ledger. Leave the grant revoked. Issue #387 stays open until both real
   outcomes are demonstrated.

If promotion fails, stop new enrollment, retain audit evidence, restore the previous
Herd image/package/config/catalog and compatible idle state, and restore the old
DomusMind image/Compose/key configuration. The additive nullable zone column can
remain with the old application; do not drop it merely to revert binaries. Restore
the database only from the verified recovery point when necessary and with no
intervening user writes to discard. Revoke any attempted grant through DomusMind;
rollback alone never revokes consent. Retest health and metadata without running
a model or granting access again.


## Corrective local verification

DomusMind's full backend suite passed against a disposable PostgreSQL instance:
936 tests, zero skipped. This includes the actual EF migration path; no production
household data was used. The final affected API suite passed 89 tests, including rejection of
broad household bearer tokens at the named-grant metadata endpoint. Web build,
lint (existing warnings) and 63 tests passed. Eight synthetic browser scenarios
exercise manager save and non-manager read-only state on desktop/mobile and both
themes. They caught a missing thunk field; forwarding is fixed and the scenarios
now pass. Product verification has 1,150 current citations and no stale/tampered/
unresolved references. Existing draft provenance warnings remain.

The local dependency restore also reports existing NuGet security advisories,
including Microsoft.Bcl.Cryptography and Microsoft.Kiota.Abstractions; these were
not introduced or upgraded by this change. Preserve that finding for independent
review and the native dependency/CodeQL checks. Local success does not waive it.
Independent review, current-head CI and merge of these corrective commits remain
separate requirements. No corrective source, real grant or household setting has
been promoted in DomusMind.


### Narrow pilot enforcement and recovery qualification

The prepared overlay now enables `Mcp:OAuth:HerdOnly`. In this mode the server
seeds only the named Herd client, advertises only the agenda scope in protected
resource metadata, rejects generic-client authorization/token requests, and denies
pre-existing broad bearer tokens at the MCP boundary. Configuration refuses
HouseholdWrites=true in this pilot. The affected API suite includes the
selected-child read/revocation journey in this restricted mode and broad-token
denial after restriction. A small frontend regression verifies that the settings
thunk actually sends the manager's timezone; the web suite now has 63 passing tests.

A consistent actual Node Home database dump, existing Compose/.env and Data
Protection key backup were created privately without changing any service. The
actual dump was successfully restored into disposable PostgreSQL with network
access disabled; only schema/migration metadata was inspected (32 migrations).
The portable restore used --no-owner --no-privileges; database role provisioning
was not tested and remains part of the actual operator recovery procedure.
An initial fixture attempt raced PostgreSQL's temporary initialization server;
the corrected qualification waits for final initialization. This was a test
startup problem, not an unsuccessful production restore. Certificate restart
persistence and real transport remain unverified. Refresh recovery points if
production changes before promotion.


### Delegated time projection interoperability fix

Cross-repository inspection found that the legacy member-agenda DTO marks native
civil EventTime values as UTC. Direct conversion in Herd would shift the user's
native event time. The selected-child MCP projection now interprets native timed
events using the official household zone, rejects ambiguous/nonexistent DST times,
and retains actual imported UTC instants. Imported all-day events recover their
calendar labels in the recorded provider zone (preserving the provider end
boundary); a missing source zone is unavailable rather than a guessed date.
Sync now populates the existing nullable OriginalTimezone column on inserts and
updates; its previously missing assignment was exposed by the integration test.
The optional OriginalTimezone field is carried from stored imports into
the member DTO for that projection; other reader timestamp values are unchanged.
The final 89-test API suite proves native time normalization, both DST failure
cases, imported instant agreement and provider all-day labels. Native all-day
labels retain the existing member-agenda representation.
