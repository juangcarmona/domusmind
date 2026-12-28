# Design

<!-- pdac-scope: none reason="Architecture and implementation plan; the proposal and spec own product citations." -->

Governing sources: BC-HOMES-AND-OPERATION, UC-ASK-ABOUT-THE-HOME, UC-MANAGE-INTEGRATION-CONNECTION, BR-HOME-ACCESS, BR-CONFIGURED-IS-NOT-AUTHORIZED, FR-HOME-READINGS, FR-HOME-ACTIONS, ADR-0015, ADR-0017, ADR-0022, ADR-0023, ADR-0024, ADR-0025, ADR-0026, ADR-0028, arc42 sections 05, 06 and 08, and the platform L2/L3 views.

Each connection has an opaque identity, private credential reference, reviewed operations and independent configured, enabled, authorized and verified facts. A newly discovered Home Assistant entity starts unclassified. Every read resolves a unique connection, room and entity, checks the current connection and entity grants, obtains a value through a bounded adapter, then checks authority again before releasing the result. The adapter returns observation time, unit and source; unreachable, unavailable and ambiguous are distinct outcomes. No outside weather substitution exists.

The core remains the only Telegram polling owner. Its current audience and actor checks precede any home read or action. Every action requires the requesting member's confirmation and a fresh authority check; security devices are restricted to adults in web Chats. A sent command with an uncertain result is not repeated. The integration contract does not expose a polling method or bot token to agents.

For supported Home Assistant access, use its authenticated REST APIs for state and service calls, since they carry the entity identity needed for a bounded operation. A WebSocket event subscription may update freshness later, but must never itself grant access. Home Assistant's MCP server exposes broad AI tool sets, including administrative tools, so it is not the selected bounded transport. MCP is also not the agents host transport under ADR-0022. Camera images stay outside model inputs and persistent storage under BR-HOME-ACCESS. API comparison sources: [REST API](https://contributors.home-assistant.io/core/internals/rest-api/), [WebSocket API](https://contributors.home-assistant.io/core/internals/websocket-api/), [MCP server](https://www.home-assistant.io/integrations/mcp_server/).

## Coverage matrix

| Capability | REST API | MCP | Event stream | Increment | Gap |
| --- | --- | --- | --- | --- | --- |
| Entity discovery and classification | `GET /api/states` provides entities, but classification needs manager input | Broad tool set not selected | State change notice can prompt refresh | Catalogue first | Manager classification UI and room registry lookup |
| Sensor and device state | `GET /api/states/<entity_id>` carries state and timestamps | Broad tool set not selected | `subscribe_events` can signal change | First read | Live verification |
| Presence | State read for a reviewed presence entity | Broad tool set not selected | State change event can signal change | After state read | Unknown on disconnect |
| Camera image | `GET /api/camera_proxy/<entity_id>` | Broad tool set not selected | No image delivery | Later | Direct delivery without model or storage |
| Confirmed device action | `POST /api/services/<domain>/<service>` | Broad tool set not selected | State change may help verify | Later | Confirmation and at-most-once receipt |
| Automation/configuration edit | Refused | Refused | Refused | Never | Explicitly excluded by FR-HOME-ACTIONS |

This matrix describes the planned contract, not verified support by a particular installation. Each connected home needs its own observed coverage and reasons.

## Rollback

Disable one connection and stop using its operations without changing the others. Do not move or restart the Telegram receiver. Schema rollback requires a reviewed migration and backup before any deployment.
