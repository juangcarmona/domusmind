---
id: SB-ASSIGNMENT-USER-PROMPT
type: structured-behaviour
title: A selected agent repeats the prompt the member wrote
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - A member opens a conversation with an eligible agent
  - The member asks that agent to check a synthetic conference programme every morning
  - The member edits the proposed prompt to include only 30-minute sessions that accept first-time speakers and require no travel
  - The preview shows the exact prompt, agent, authorized public source, timing and private destination
when: The member confirms and the next two eligible occurrences run
then:
  - Each occurrence reaches the selected agent with the same saved user prompt and all three criteria
  - Each result is delivered only to the approved destination and contains the public sources it used
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

The member defines the work and its criteria. The same saved prompt runs on future occasions.

## Boundaries

The test verifies prompt and context delivery with scripted model output. A separate local-model run measures how well the agent follows the criteria.
