---
id: ACT-TELEGRAM-PUBLICATION-SCHEDULER
type: actor
title: "Authorized family publication scheduler"
status: active
actor-kind: scheduled-process
---
## Purpose

Initiate a household's explicitly enabled read-only group publication when its configured local occurrence is due.

## Goals

Publish the approved result once per eligible occurrence without stale backlog, unauthorized disclosure or household changes.

## Responsibilities

Evaluate the job's explicit timezone, schedule, quiet hours and occurrence identity; recheck current authority before production and sending; expose skipped, failed and uncertain outcomes.

## Boundaries

It cannot enable its own job, infer a timezone, borrow a person's authority, broaden the audience or retry domain actions. It is not the calendar-import scheduler or a household Routine.
