---
id: CHG-HOME-DEVICE-CLASSIFICATION
type: product-change
title: Classify home devices once, review new ones in a queue and let the family see rooms
status: draft
base-revision: '20c7a612'
operations:
  add:
    - TERM-HOME-DEVICE
    - BR-HOME-DEVICE-REVIEW
    - UC-REVIEW-HOME-DEVICES
    - UC-VIEW-HOME-ROOM
    - FR-HOME-DEVICE-REVIEW
  modify:
    - BR-CONFIGURED-IS-NOT-AUTHORIZED
    - TERM-SECURITY-DEVICE
    - FR-HOME-READINGS
  remove: []
---

## Problem

The Product Definition says that a manager classifies or restricts each known sensor and device of a home, and that nobody can read or use a new one until it is classified. It does not say what a device is. In practice every Home Assistant entity is treated as a separate thing: one physical sensor becomes four or five items (temperature, humidity, battery, firmware), each classified by hand with the same room and kind, next to technical entities such as updates, the sun or zones.

A manager reviewing new devices can only classify or restrict them. There is no way to set one aside without either making it usable or forbidding it. Managers see technical identifiers unless the operator grants a second, separate review for Home Assistant names. The definition also does not say what a member sees when looking at a room, although an open home already lets every linked member read device states.

## Intended Product Outcome

A home device is one physical device, as Home Assistant reports it, with all its entities. A manager classifies it once: room, kind and the security-device mark apply to every entity. A manager can still restrict a single entity.

New devices wait in a review queue for each home, with Classify, Restrict and Ignore. Ignore only takes the device out of the queue and puts it in a recoverable Ignored group. It stays unclassified, so the classify-before-use rule keeps it unreadable and unusable, and no permission changes. Restrict remains distinct: nobody may read or use the device.

DomusMind suggests the room from the Home Assistant area, the kind from the entity type and the security-device mark for locks, alarms, garage doors and door sensors. Nothing is saved until a manager confirms. Technical entities stay listed, grouped and collapsed. These suggestions and the grouping were already allowed and are only made explicit.

Authorizing discovery of a home's catalogue also authorizes showing Home Assistant device and entity names to the household's managers. The separate name review goes away. It still authorizes no reading of states.

With the home open, every linked member can open a room in the web app and see its classified, unrestricted devices with their current state and its age, as BR-HOME-ACCESS already allows.

## Rationale

The owner decided these four points on 28 December 2026, with a plan of the Homes management screens as evidence (https://claude.ai/artifact/SW6rLNAzd5D55nptSaQDET):

1. A new-device queue gets Ignore, which only removes the device from the queue, distinct from Restrict.
2. Home Assistant names come with catalogue authorization.
3. Classification is per physical Home Assistant device, with per-entity restriction still possible.
4. With the home open, every family member can open a room and see its devices with their state.

Classifying per entity multiplies the work without adding safety: the room and kind of a sensor's battery are those of the sensor. A queue without Ignore pushes a manager either to open something they have not reviewed or to restrict it for good. Ignore keeps the classify-before-use guarantee intact because an ignored device is still unclassified. A manager cannot classify what they cannot recognise, and the names add nothing that discovery of the catalogue does not already disclose to the operator. The room view only makes visible what BR-HOME-ACCESS already lets the family read, so it changes no rule.

## Affected Product Areas

- Homes and Operation: a new term for a home device, a new rule for classifying and reviewing home devices, a new use case for reviewing devices and one for looking at a room, and a new requirement for the review queue.
- Connection authorization: catalogue discovery now also covers Home Assistant names for managers.
- Security devices: the mark is set per home device and may be suggested.
- Home readings: the web app room view joins Telegram and Chats as a way to read device states.
- BR-HOME-ACCESS, UC-ASK-ABOUT-THE-HOME, UC-CONTROL-HOME-DEVICE and FR-HOME-ACTIONS keep their wording: "classify" now means classifying the home device, and ignored devices are unclassified.
- Overlap: the active change CHG-HOMES-AND-RENTAL-RECORDS modifies BR-HOME-ACCESS, FR-HOME-ACTIONS, UC-CONTROL-HOME-DEVICE and BC-HOMES-AND-OPERATION and introduces dwellings and explicit device placement per dwelling. This change does not modify those artifacts, but a room belongs to a dwelling there, so whichever change is applied second must be reconciled.
- Downstream, not edited here: the OpenSpec change `openspec/changes/issue-451-telegram-and-home-assistant` (home-integrations spec), `docs/design/surfaces/homes.md` (management and room views), and the architecture's Home Assistant sections in `docs/architecture/07-deployment-view/README.md` (catalogue preflight, batch classification per entity, the separate area preview review and the separate display-name review), `docs/architecture/06-runtime-view/README.md` (agents list classified entities) and `docs/architecture/11-risks-and-technical-debt/README.md` (classification per entity in Settings).

## Open Questions

- When an ignored device's Home Assistant definition changes (a new entity, a new name, or the device removed and added again), does it return to the review queue or stay ignored?
- When a classified device gains a new entity, does the new entity take the device's classification at once, or wait for review? BR-CONFIGURED-IS-NOT-AUTHORIZED asks for a new review when behaviour changes.
- How is an entity that Home Assistant attaches to no device handled, such as a helper, a template sensor or a group: as its own home device, or in another way?
- Besides restricting it, can a manager give one entity a different room or kind from its device?
- Does the separate operator review for previewing Home Assistant areas also fold into catalogue authorization, as names do, or does it remain a separate review?
- Which name does a member see in the room view and in answers: the Home Assistant name, or a name a manager confirms? Names are disclosed to managers only.
- In the room view, are restricted devices hidden, or shown as not available?
- What does the security-device mark change for a door sensor or another device that offers no action?
- Are technical entities part of the review queue, and can a manager classify one individually from the collapsed group?
- Which of this change and CHG-HOMES-AND-RENTAL-RECORDS is applied first, and how does a room of a home relate to a dwelling's rooms and device placement?

## Product Acceptance

- A sensor with temperature, humidity, battery and firmware appears once in the queue, by its Home Assistant name, and is classified once for all four entities. Its battery can be restricted alone.
- An ignored device leaves the queue, appears under Ignored, stays unreadable and unusable, and can be classified later. No permission changed when it was ignored.
- A restricted device cannot be read or used by anyone.
- A suggested room, kind or security-device mark changes nothing until a manager confirms it. Technical entities appear grouped and collapsed.
- Managers see Home Assistant names as soon as the catalogue is authorized, without another review, and no state is readable from that authorization alone.
- With the home open, a child such as Vera can open the living room and see its classified, unrestricted devices with their state and age.

## Out of Scope

Screen layout, navigation and wording of the Homes pages, technical design, data migration of existing per-entity classifications, delivery order, and changes to Home Assistant itself. Dwellings, device placement across dwellings and rental records stay in CHG-HOMES-AND-RENTAL-RECORDS. Which actions can be performed on devices does not change.
