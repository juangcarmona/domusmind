---
id: UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
type: use-case
title: Authorize Elephant to read selected child agendas
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-FAMILY
uses-terms:
  - TERM-HOUSEHOLD
  - TERM-HOUSEHOLD-SETTINGS
---

## Goal

Elephant is the agent that earlier definitions call Shepherd. The identifier of this use case keeps the old name.

A current household adult grants Elephant individually revocable access to the
agenda of explicitly selected children without creating a member or sharing a login.

## Trigger

The adult requests the supervised read-only Elephant connection.

## Preconditions

The adult is authenticated and currently authorized for the household. Official
household timezone is configured by a manager before relative-date agenda answers.

## Main Flow

1. The adult identifies Elephant and selects the household and intended children in DomusMind.
2. DomusMind records the named grant, selected child set, agenda-only scope and expiry.
3. Elephant reads only the permitted child agendas for the explicit household-local date.
4. The adult inspects or revokes the grant in DomusMind.
5. Revocation denies the next fresh read and prevents cached family-content replay.

## Alternative Flows

A complete successful read with no permitted events is explicitly empty. Missing
zone, denial, incomplete coverage and source failure remain distinct outcomes.

## Failure Conditions

Expired or revoked grant, loss of adult authority, wrong household or child, wrong
client/resource and every write request are rejected without broader access.

## Postconditions

Safe metadata attributes the grant and outcome. No family member was invented,
no password was shared, and household write authority was not granted.
