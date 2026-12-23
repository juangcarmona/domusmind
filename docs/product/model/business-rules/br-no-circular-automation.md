---
id: BR-NO-CIRCULAR-AUTOMATION
type: business-rule
title: "Working agents do not approve their own rules"
status: draft
applies-to:
  - BC-AGENTS
---

## Rule

An agent MUST NOT approve a product, architecture or security change, activate its own instructions or skills, give itself a standing permission, widen a permission or limit, start again after being stopped, or start unlimited development work. It may propose any of these. A person with that authority decides, except for small skill changes that BR-SKILL-ACTIVATION lets an independent check activate.

Agents that work for the family or on infrastructure MUST NOT hold software-development credentials.

## Rationale

An agent that can change what it is allowed to do has no real limits.

## Examples

- An agent finds a better way to read menus. It proposes a new skill version and keeps using the active one until the independent check or a person activates the new one.

## Exceptions

None. Automatic delivery steps under an accepted standing policy (issue #456) act within decisions people have already accepted.
