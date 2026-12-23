---
id: BC-KNOWLEDGE
type: bounded-context
title: "Knowledge and memory"
status: draft
---

## Responsibility

Owns the searchable passages derived from sources that others publish, what agents remember about the family, household contacts, the connections between all of it, and the working memory agents keep between sessions. It returns evidence that can be traced to its source.

## Language

A **source** is something another context publishes for search. A **remembered fact** is something a member told an agent. A **household contact** is a person or organisation the family deals with. **Agent memory** is what an agent keeps to continue its work. A **handoff** is a sealed, complete set of context for a named recipient.

## Boundaries

- Passages, vectors and summaries are derived. The publishing context keeps the original and decides who may read it.
- Search answers "which passages match". It does not answer the person's question or decide household permissions.
- Memory never replaces a household record, an accepted decision or a current permission.
- The record of removals is authoritative and is kept apart from the data it protects.

## External Relationships

- Household Documents publishes current, authorized versions and removes them.
- Assets, Calendar and the other areas keep their records. This context connects them and changes none.
- Agents write and read their own memory and open handoffs addressed to them.
