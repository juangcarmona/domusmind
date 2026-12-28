# DMARCH suppression register

Every suppression of a `DMARCH` rule (ADR-0024) is listed here with its rule, location, reason, owner and review date. A suppression uses the smallest scope (`[SuppressMessage]` on one type or member; `#pragma`, assembly-level and category-wide suppressions are rejected) and its justification repeats the reason, owner and review date. A blanket `NoWarn` or severity downgrade for `DMARCH*` is not allowed. A test fails when a review date has passed.

| Rule | Location | Reason | Owner | Review date |
| --- | --- | --- | --- | --- |

No suppression is registered. The module-scoped rules do not run on the current layer projects (see section 08, architecture enforcement); existing non-conformance in `DomusMind.Application` is recorded as debt in section 11, not suppressed here.
