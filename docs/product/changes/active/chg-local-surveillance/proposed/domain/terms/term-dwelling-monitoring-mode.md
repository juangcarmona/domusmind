---
id: TERM-DWELLING-MONITORING-MODE
type: domain-term
title: Dwelling monitoring mode
status: draft
defined-in: BC-HOMES-AND-OPERATION
uses-terms: [TERM-INTEGRATION-CONNECTION]
---

## Definition

The operating setting of a surveillance configuration for a defined set of cameras in a connected dwelling. The setting determines whether the selected recording policy is active.

## Distinguish From

The requested setting, the machine’s applied setting, recording activity and failures are separate facts. Different cameras can have different results under the same policy.

## Usage

Show whether the machine has applied the requested configuration. Show the last observation time and distinguish stale history from current evidence. Before the first observation the mode is unknown.
