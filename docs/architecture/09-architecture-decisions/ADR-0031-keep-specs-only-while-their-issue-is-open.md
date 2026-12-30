---
id: ADR-0031
title: Keep specs only while their issue is open
status: Proposed
date: "2026-12-30"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0031: Keep specs only while their issue is open

The owner decided the direction on 29 December 2026 in [#612](https://github.com/juangcarmona/domusmind/issues/612). This record states it with its consequences and waits for the owner's acceptance.

## Context

The repository described its behaviour twice: in the product model and in permanent OpenSpec specs. On 29 December 2026 there were 11 specs with 282 scenarios and 47 markers of a difference with the model. Nobody had decided those differences. They appeared because a spec written for one delivery stayed as a description after the product had moved on.

Retiring ten of the specs showed the cost. Comparing each sentence with the model and with the code found more than fifty defects and missing parts that both documents had hidden, because each reader trusted a different one.

A spec is still useful while work is open. It lets a person or several agents agree on what is wanted, divide it and test it.

## Decision

1. **What the product does is in the product model, and how it is built is in the architecture.** There is no permanent spec.
2. **A spec lives while its issue is open.** An OpenSpec change starts from the product model, the architecture and the tests that cite them. New behaviour enters the model first, through a Product Change.
3. **The last task of a change empties it and deletes it.** It is not archived. Git keeps its history.
4. **What is worth keeping moves to its permanent place:**

   | In the change | At the end |
   | --- | --- |
   | Scenarios | Structured Behaviours, with the tests that cite them |
   | A product decision | The product model, through a Product Change |
   | A technical decision and the alternatives rejected | An ADR or the architecture |
   | What was not done | An issue, or section 11 |
   | Why it was done this way | The description of the pull request |

5. **The pull request that closes the issue lists what the change leaves behind.** The owner reviews that list.
6. **A check enforces the part that files can show.** It fails a pull request that adds to `openspec/specs/`, archives a change, or closes an issue whose folder is still there.

## Alternatives considered

- **Keep the specs and refresh them.** It needs two descriptions of the same behaviour to agree for ever, and the 47 markers show that they did not.
- **Stop using OpenSpec.** It would lose the help it gives during an issue, above all when several agents share the work.
- **Archive finished changes.** The archive is one more place that looks like documentation and that nobody corrects.

## Consequences

- A reader has one place for behaviour and one for construction.
- A decision can be lost if it is not moved before the folder goes. The check cannot see that. The list in the pull request and the owner's review are the protection.
- The `provenance` of many model artifacts names specs that no longer exist. It says where they were recovered from. The last commit that contains each one is in [the documentation map](../../README.md#history).
- ProductShape and OpenSpec ask for permanent specs in their generated instructions. Where they disagree with this record, this record applies here.

## References

- [#610](https://github.com/juangcarmona/domusmind/issues/610), the procedure proved with Lists
- [#612](https://github.com/juangcarmona/domusmind/issues/612), progress by area
- [`check-throwaway-specs.mjs`](../../../scripts/check-throwaway-specs.mjs)
