---
id: TERM-TELEGRAM-JOB-AUTHORIZATION
type: domain-term
title: "Scheduled publication authorization"
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-TELEGRAM-BOT-IDENTITY
---
## Definition

A household manager's explicit, revocable permission for one named job to read a bounded information scope, use a named producer and publish approved results to a specific paired group on a configured schedule in an explicitly selected IANA timezone. It records the authorized audience and enabling actor separately from any invoking person.

## Distinguish From

A pairing enables no schedule by itself. A human's read access, a child-agenda integration grant and a household write permission are not this publication authorization.

## Usage

The manager can enable, pause and revoke a job. Scope, producer, destination, timezone, schedule and quiet hours are inspectable. Material changes require explicit enablement again; revoked authority cannot be revived by retrying an old occurrence.
