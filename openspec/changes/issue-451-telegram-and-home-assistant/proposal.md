# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #451 needs bounded access to multiple Home Assistant installations while preserving the core's sole Telegram receiver. The product model already owns the requested behavior; this change adds contracts and incremental coverage without changing product intent.

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:a234962f02316f9e59f396493e0efc1b424c9c9f3ac1e689089873af13db6a3d" -->
<!-- pdac:cite id="BR-CONFIGURED-IS-NOT-AUTHORIZED" digest="sha256:41526ec53a90ed9cfe1da24249f24e8c46a793bc39bb07f6113e62a37402c60a" -->
<!-- pdac:cite id="FR-HOME-READINGS" digest="sha256:ed74ccc6146a3b18ee170d0894e768dc42fa901a4fc13eaf278c8c6ce22804e7" -->
<!-- pdac:cite id="FR-INTEGRATION-CONNECTIONS" digest="sha256:82fd84a0b97666d7d7915d6053cfaa94238914823a116370dd2ebf67d61a4706" -->

## What changes

- Extend the existing Operation module in the Homes and Operation context with an independent identity, reviewed operation catalogue and state for each Home Assistant connection.
- Resolve authorized home, room and sensor before reading; return source, unit and observation time or an explicit unavailable/ambiguous result.
- Keep Telegram ingress, audience checks, confirmations and uncertain delivery in the core's existing receiver. Expose bounded home capabilities to that path through contracts.
- Publish incremental Home Assistant coverage with explicit unsupported operations and reasons.
- Test with simulated Telegram and Home Assistant responses only.

## Decisions from accepted records

| Question | Decision | Source |
| --- | --- | --- |
| Telegram receiver ownership | One receiver, position and lease in the core API; no transfer | ADR-0015 decision 1; ADR-0017 decision 2 |
| Agent access | Work-bound typed core tools, with core rechecking the grant on every call | ADR-0022 decisions 2, 3 and 6 |
| Integration ownership | Core's Homes and Operation module owns connections and permissions | BC-HOMES-AND-OPERATION; ADR-0017 decision 2; platform target containers L2 |
| New module form | Own assembly, schema and DbContext; one file per use case and endpoint | ADR-0023; ADR-0026 |
| Model routing | Only the core calls models; no integration credential or address in model input | ADR-0028; BR-CONFIGURED-IS-NOT-AUTHORIZED |
| Coverage | Incremental reviewed operations, with missing capabilities visible per home | FR-HOME-READINGS; FR-INTEGRATION-CONNECTIONS |

## Dependencies and gaps

Agent tool wiring depends on #450 / draft PR #487. The issue mentions an installed state, but FR-INTEGRATION-CONNECTIONS defines configured, enabled, authorized and verified; installation is reported as a coverage fact, not treated as a fifth authorization state. No receiver handover is authorized. Live Home Assistant or Telegram verification requires separate operator provisioning; synthetic tests establish contract behavior only.
