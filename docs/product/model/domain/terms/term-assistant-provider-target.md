---
id: TERM-ASSISTANT-PROVIDER-TARGET
type: domain-term
title: Assistant provider target
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms: []
---

## Definition

One configured endpoint and model that may receive an assistant request and the authorized household context needed to answer it or to understand a requested household change.

## Distinguish From

- A household member's authorization determines which context the target may receive; configuring a target grants no data access.

## Usage

The installation configures the endpoints and their models. One is local when it runs where the household controls it, and hosted otherwise. A hosted one can answer only after a manager selects it (BR-HOUSEHOLD-CONTENT-PROCESSING). Endpoint credentials are secrets that the product never shows.
