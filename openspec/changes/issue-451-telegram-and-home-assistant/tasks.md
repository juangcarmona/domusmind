# Tasks

<!-- pdac-scope: none reason="Implementation checklist; the proposal and spec own product citations." -->

- [x] Slice 1: Add independent connection contracts and synthetic tests for reviewed operations, state and revocation.
- [x] Slice 2: Add per-home entity classification and coverage persistence with simulated Home Assistant discovery.
- [x] Slice 3: Add bounded reading resolution, freshness and authorization recheck with synthetic adapter tests.
- [x] Slice 4: Connect authorized read results to the existing Telegram and Chats paths, preserving receiver and audience checks. A manager opens a home to the household after the disclosure; members read through the public `IHomeConversations` port from Telegram and from the Chats `read_home` tool; the production member grant is `FamilyMemberReadGrant`. Gaps (manager screens, real adapter, credential custody) are in evidence.md.
- [x] Slice 5: Add confirmed actions and at-most-once uncertain-result handling; publish evidence and adversarial review. Actions are persisted when shown, confirmed once by the requesting member, claimed uniquely before sending; security devices only for adults in web Chats; unconfirmed results are reported as unknown and never repeated. Gaps are in evidence.md.
