# Evidence

<!-- pdac-scope: none reason="Verification record; the proposal and spec own product citations." -->

## Result

Built and tested on 2026-12-25 against PostgreSQL 17 (local container).

| Check | Result |
| --- | --- |
| `dotnet build DomusMind.slnx -c Release -m:1 --disable-build-servers -nodeReuse:false` | 0 warnings, 0 errors |
| Targeted tests on the projects touched | Domain 262, Application 578, Platform 67, Api 657, Infrastructure 441 (10 skipped, existing), ArchitectureTests 175: all passed |
| `prodshape validate` | 0 errors; warnings are existing draft artifacts |
| `prodshape change apply CHG-NOTICES-THREAD-AND-OPERATOR-RESULTS` | applied; 12 stale citations refreshed |
| `prodshape citations verify --provider openspec` | all current, 0 unclassified |
| `prodshape citations verify docs/architecture` | 190 citations, 190 current |
| `openspec validate --all`, `arcshape validate --links` | valid |

## What the tests prove

| Requirement | Tests |
| --- | --- |
| The Notices thread has one participant and a member cannot create one | `NoticesThreadTests` (Domain) |
| A notice names its agent and answers no message | `NoticesThreadTests` (Domain) |
| One thread per member, one message per delivery key, nothing stored for a stranger or blank text | `ChatPublicationsTests` (Application) |
| The sink fans out to every channel and reports no channel when none is registered; the chat channel maps the outcomes | `ChannelPublicationSinkTests` (Platform) |
| Another operator publishing, a transfer of ownership, publishing twice, a creator who left, an uncertain send found by the check, a host without Chats | `WorkTriggerDeliveryTests` (Api, through the publish endpoint and the real default sink) |
| The migration `AddNoticeAgentName` goes up and down with the rows kept | `ChatsMigrationPostgreSqlTests` |

## Gaps

- Telegram delivery of operator-only results is not built; it waits for private Telegram pairing (section 11).
- No family-group or personal-agent audience exists on triggers, so only the operator-only audience is delivered.
- The Notices thread has no screen; Chats is a read-only archive on screen.
- The unique-violation path of two simultaneous first notices (same thread identifier) is handled in code but not raced in a test.
- No live agent or model run.

## Operator steps

Apply the Chats migration `AddNoticeAgentName` (adds a nullable column). To roll back, run the Chats module Down before reverting the image.
