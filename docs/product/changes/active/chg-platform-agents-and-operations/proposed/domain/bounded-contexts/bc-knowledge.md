---
id: BC-KNOWLEDGE
type: bounded-context
title: "Knowledge and memory"
status: draft
---

## Responsibility

Owns the searchable passages derived from sources that others publish, and the memory agents keep between sessions. It returns evidence that can be traced to its source.

## Language

A **source** is something another context publishes for search. **Agent memory** is what an agent keeps to continue its work. A **handoff** is a sealed, complete set of context for a named recipient.

## Boundaries

- Passages, vectors and summaries are derived. The publishing context keeps the original and decides who may read it.
- Search answers "which passages match". It does not answer the person's question or decide household permissions.
- Memory never replaces a household record, an accepted decision or a current permission.
- The record of removals is authoritative and is kept apart from the data it protects.

## External Relationships

- Household Documents publishes current, authorized versions and removes them.
- Agents write and read their own memory and open handoffs addressed to them.
