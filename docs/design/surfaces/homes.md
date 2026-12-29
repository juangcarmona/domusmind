---
title: Surface design — Homes
status: Proposed
audience: Product / Design / Engineering
scope: Dwelling navigation, daily use, household management and connection setup
---

# Homes

This design proposes the navigation for [#526](https://github.com/juangcarmona/domusmind/issues/526) and the first dwelling record [#536](https://github.com/juangcarmona/domusmind/issues/536). The [Homes and rental records Product Change](../../product/changes/active/chg-homes-and-rental-records/change.md) owns the proposed dwelling behavior. Existing Home Assistant actions retain their current authority under [#451](https://github.com/juangcarmona/domusmind/issues/451).

## What the current screen makes difficult

| Current path | Effect | Proposed path |
| --- | --- | --- |
| Settings → Homes | A member must enter configuration before locating a house. | Homes in the main navigation opens a compact list. |
| All connection cards, entity lists and administrator controls on the same screen | Finding a house or room requires scrolling past other houses and setup controls. | Select the house first. Open Rooms, Devices or Manage only for that house. |
| A registered connection supplies the displayed house | A dwelling without Home Assistant has no place. A single installation can report devices in multiple physical sites. | A dwelling has its own identity and references connections separately. Device placement is an explicit household choice. |
| Camera access primarily surfaces in Chats | The user starts with a capability and then has to locate the house. | Open the house or room first. Show its authorized camera actions in context. |
| Discovery, verification, household permission and day-to-day use share the same visual weight | A detected entity can look usable or physically assigned. | Show room and device placement in the operating view. Put review, connection state and permissions behind a management link. |

## Navigation

| Level | Contents | Primary interaction |
| --- | --- | --- |
| `/homes` | A compact list of dwellings with name, location or use when recorded, and a short status for the connected installation if there is one. | Select a dwelling. Authorized managers can add one. |
| `/homes/:dwellingId` | House overview with its rooms, authorized readings and any actions relevant to that house. | Open a room, view all devices or enter Manage. |
| `/homes/:dwellingId/rooms/:roomId` | Devices and readings assigned to that room. | Inspect or use a device within existing permissions. |
| `/homes/:dwellingId/devices` | Compact list of assigned devices with room and supported capabilities. | Filter by room or type. Inspect a device without losing the list context. |
| `/homes/:dwellingId/manage` | House details, rooms, inventory placement and household access. | Edit, assign in bulk or follow the link to the installation in Settings. |
| `/settings?tab=homes` | Home Assistant connection registration, source discovery, verification, and operating status. | Add, verify or repair a connection within the existing operator policy. |

Route names are proposed. A dwelling ID is independent of the Home Assistant connection ID. Room links need a stable room identity before they can be shipped. Keep the existing Settings link useful so a bookmarked configuration screen can still reach technical setup. Links that begin in Chats or Inventory should resolve through the same house and room navigation.

On desktop, keep the application rail, a compact heading and a list or workspace. Keep a device detail in the adjacent inspector when space permits. On mobile, show one level at a time with an explicit back link. Preserve the selected dwelling, room and filter in the URL so Back, reload and direct links work. Use headings and rows to show hierarchy, with quiet borders at the existing product scale. Keep touch targets usable while using compact desktop controls.

## Connection-backed homes

The current directory groups assigned connections by their recorded home ID. A household manager sees assigned homes with incomplete setup and can open a dedicated management page for each home. Other linked members see homes with household access open. The overview shows compact, expandable room cards with device identifiers and types. It offers snapshots only from that home's eligible cameras. A manager can select eligible devices individually or by room and apply one batch per connection directly from the house overview. A blank field preserves the current value for each selected device. A room move preserves security device types and flags. The view separates unassigned devices from room cards and restores the current grouping after a successful save. Settings retains technical connection work. Creating a dwelling without a connection, stable room links and individual device readings from the home overview depend on the corresponding product slices.

<!-- pdac:cite id="BR-HOME-ACCESS" digest="sha256:38efabbb5aeaf0d92c74c8d3d2a8670c91a2157a930dbae52bd7ad29b8376513" -->

## Daily use, management and connection setup

- **Daily use.** A member starts from a house or room and sees the capabilities they can use now. A reading shows its source and freshness. A device with an unsupported or unverified operation has a clear status. Camera controls surface only when the existing authorization permits them.
- **Management.** An authorized manager edits the house, rooms and placement here. Review changes in bulk with explicit scope, selected entities and a preview. Show already-assigned, pending and excluded entities with distinct empty states. Keep discovery evidence available so a manager can diagnose an incorrect placement.
- **Settings.** The operator manages endpoints, credential references, observed capability definitions, discovery, verification and connectivity. A domestic user can understand a disconnected house without seeing deploy-time addresses, tokens or verification forms. House management may link to the corresponding operator view for authorized users.

Each dwelling owns its own room and device view. If both installations report the same camera, the manager reviews the duplicate, chooses the physical placement and verifies the intended source. A source may keep reporting that camera for its own automation. Setting the placement in DomusMind does not modify Home Assistant. For a third house without a connection, show its dwelling record and any linked Inventory entries. Opening Cameras in one house must never silently show a camera from the other house.

## Delivery order

1. **Dwelling index and detail.** Implement the independent dwelling identity from #536, the main navigation entry and a compact overview. Validate multiple houses, a house without a connection, Back and direct links. During the transition, current connection IDs may link to the existing technical view; they do not become dwelling identities.
2. **Rooms and devices.** Adopt explicit room and device placement, keep cross-house duplicates visible to managers for review, and move daily reading and camera entry into the relevant house. Reuse existing reviewed Home Assistant commands and authorization. Validate two houses with the same room and sensor names.
3. **Management and settings.** Move editing and bulk placement into the house. Keep registration and connection operations in Settings. Verify that a household member can use an authorized capability while a manager and an operator each see only their own controls. Existing access policy governs the release until the Product Change authorizes any new audience.
4. **Later capabilities.** Add rental records, new automation effects and broad camera controls in their owning slices when the corresponding business rules are approved. Those features do not block the hierarchy of Homes, house, room and device.

## Acceptance checks

- From the main navigation, reach a house in two clicks and a room in three. The browser back button restores the prior level, selected house and relevant filter.
- At 393 px and at desktop width, the same authorized information is reachable with visible focus, headings and status labels. Validate a long house name, empty house, disconnected source and denied capability.
- The default use view never renders unassigned entities as located devices. A manager can review a duplicate and confirm the correct house without changing the source automation.
- Each shared control uses the DomusMind tokens and the compact desktop scale. Use the existing browser and accessibility checks with a real wide viewport and a small mobile viewport.
