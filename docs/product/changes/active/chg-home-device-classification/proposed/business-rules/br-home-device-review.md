---
id: BR-HOME-DEVICE-REVIEW
type: business-rule
title: "A manager classifies each home device once"
status: draft
applies-to:
  - BC-HOMES-AND-OPERATION
uses-terms:
  - TERM-HOME-DEVICE
  - TERM-SECURITY-DEVICE
  - TERM-INTEGRATION-CONNECTION
  - TERM-MANAGER
---

## Rule

**Classification**

- Settings MUST list each home's known sensors and devices as home devices, each with its entities.
- A manager classifies a home device once: its room, its kind and whether it is a security device. The classification applies to all its entities.
- A manager can restrict a whole home device or a single entity of it. Nobody can read or use what is restricted.
- Nobody can read or use a home device until a manager classifies it (BR-HOME-ACCESS).

**Review queue**

- New home devices wait in a review queue for their home. From the queue a manager can classify, restrict or ignore each one.
- Ignore only takes the device out of the queue. It stays unclassified, so nobody can read or use it, and it changes no permission. It goes to an Ignored group, from which a manager can classify or restrict it later.
- Restrict is not Ignore: a restricted device is classified as not readable and not usable by anyone.

**Suggestions and grouping**

- DomusMind may suggest a room from the Home Assistant area, a kind from the entity type and the security-device mark for locks, alarms, garage doors and door sensors. Nothing is saved until a manager confirms it.
- Technical entities stay listed but grouped and collapsed: updates, identify buttons, battery and link-quality diagnostics, the sun, zones, persons and trackers.

**Names**

- Managers see the Home Assistant names of devices and entities, not only their technical identifiers, once the operator has authorized discovery of the home's catalogue (BR-CONFIGURED-IS-NOT-AUTHORIZED).

## Rationale

The owner decided on 28 December 2026 that a physical sensor that appears as several entities is classified once, as one device, and that a manager can still restrict a single entity. Classifying each entity separately repeated the same room and kind for every reading of one sensor.

The owner also decided that a review queue needs Ignore, distinct from Restrict, for devices a manager does not want to deal with now. Ignoring only clears the queue. The classify-before-use rule keeps an ignored device unreadable, so ignoring never opens or closes anything.

Suggestions from Home Assistant areas, entity types and known security device types were already allowed. They stay suggestions until a manager confirms them, and grouping technical entities keeps them out of the way without hiding them.

## Examples

- A new sensor reports temperature, humidity, battery and firmware. The queue shows it once, with the room suggested from its Home Assistant area. The manager confirms the living room and "climate sensor", and all four entities take them.
- The manager restricts the sensor's battery entity. Temperature and humidity stay readable.
- The manager ignores a smart plug. It leaves the queue and appears under Ignored. Vera asks about it and is told that it is not available until a manager classifies it.
- A new front-door lock is suggested as a lock and a security device. Nothing changes until the manager confirms. After that, only adults can use it from Chats.

## Exceptions

None.
