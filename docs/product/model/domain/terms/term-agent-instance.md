---
id: TERM-AGENT-INSTANCE
type: domain-term
title: Named agent instance
status: draft
defined-in: BC-AGENTS
uses-terms: [TERM-AGENT-TYPE]
---

## Definition

One configured agent with a stable identity, a type, a display name and its own editable instructions. The display name defaults to the type name when the person leaves it blank. Several distinct instances can have the same type.

## Distinguish From

The type supplies starting instructions and tools. The display name is how a person addresses the instance. Its identity is what an assignment, channel or grant refers to. An assignment prompt describes a particular recurring job for that instance.

## Usage

Jeffrey and Atlas can both be of type Owl. An assignment for Jeffrey keeps referring to the same instance if a manager renames him.
