# Browser end-to-end reports

The `engineering-site` workflow runs the selected browser journey on manual
dispatch, nightly, and on the pull requests that [can affect it](devops.md#superseded-runs-and-browser-journeys). The nightly gate skips when the current
`main` commit already has a published report. Manual dispatch always reruns it.
The workflow starts an ephemeral PostgreSQL service, runs the API and Vite app,
picks free loopback ports right before starting them, and uses only generated household names and credentials in that disposable
database.

The `Browser journeys` job names every spec in `src/web/app/e2e/` except
`development-bff.e2e.ts`, which the development BFF workflow runs in the
Aspire/Keycloak environment. `tools/e2e-report/coverage.test.mjs` fails when a
spec is named by neither workflow. An unavailable BFF environment is therefore not included as a
skipped test in the household report. A selected skipped or flaky test remains
inconclusive, and an absent result or HTML report is missing evidence. Failed,
inconclusive and missing-evidence reports are retained and fail the report gate;
they never count as passing verification.

The [complete Structured Behaviour assessment](engineering-e2e-assessment.md) records the accepted inventory, partial existing assertions, lifecycle obligations and remaining E2E gaps for #329. It is a source-bound assessment, not a passing execution report.

## Initial journey selection

| Journey | Product source | Browser evidence |
| --- | --- | --- |
| First-run setup, household creation, adding the manager and a member, then reaching today's household Agenda | [Start a household and reach a working Agenda](product/model/journeys/jrn-product-onboard-household.md); [Create a household](product/model/use-cases/uc-family-create-household.md); [Where the Agenda opens](product/model/business-rules/br-agenda-default-entry-state.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Navigate from Agenda to Lists with the shared shell retained | [Moving from the Agenda to Lists keeps the shell](product/model/behaviours/sb-web-navigate-agenda-to-lists.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Create and update a household Plan on a phone and verify its Agenda projection | [What matters today?](product/model/journeys/jrn-product-what-matters-today.md); [See the household Agenda](product/model/use-cases/uc-agenda-view-household-agenda.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Assign a recipe to a meal slot, request the shared shopping list, and verify its ingredients and Agenda projection | [Plan the week](product/model/journeys/jrn-meals-plan-the-week.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Send an address that no longer exists to the Agenda, and save a dated Agenda note that persists after a reload | [Conversation access](product/model/business-rules/br-chat-member-access.md); [Calendar](product/model/domain/bounded-contexts/bc-calendar.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Reopen a private agent conversation and see the original request after reload | [Conversation access](product/model/business-rules/br-chat-member-access.md); [Ask an agent](product/model/use-cases/uc-chat-ask-assistant.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |
| Capture a reusable list item, check and uncheck it, and observe a live item update across two browser sessions | [Reuse a list](product/model/journeys/jrn-lists-reuse-a-list.md) | [`household-onboarding.e2e.ts`](../src/web/app/e2e/household-onboarding.e2e.ts) |

`lists.e2e.ts` checks what a person sees of Lists, one Structured Behaviour in each
test, against the composed system. It signs in with the account that the onboarding
journey leaves behind, and creates its own lists. Alone, on an empty database, it
sets up the household itself. The rules and refusals of Lists are checked through the
API, in `tests/backend/DomusMind.Api.Tests/Lists/Behaviours`. It also archives, finds,
restores and deletes a list, on a desktop and on a phone.

`tasks.e2e.ts` does the same for tasks and routines. Their rules and refusals are checked
in `tests/backend/DomusMind.Api.Tests/Tasks/Behaviours`.
The onboarding journey needs an empty database, so it is the first project of
`playwright.config.ts` and runs before every other file.
`areas.e2e.ts` covers Areas, with their rules in `tests/backend/DomusMind.Api.Tests/Responsibilities/Behaviours`.
`meals.e2e.ts` covers Meals and Recipes, with their rules in `tests/backend/DomusMind.Api.Tests/MealPlanning/Behaviours`.
`people.e2e.ts` covers the household and its people. Their rules, and the invitations and sessions of an installation behind an
OIDC provider, are in `tests/backend/DomusMind.Api.Tests/Family/Behaviours`.
`calendar.e2e.ts` covers Plans, dated notes, private calendar links and the Agenda. Their rules, and Outlook with a simulated account, are in
`tests/backend/DomusMind.Api.Tests/Calendar/Behaviours`.
`reminders.e2e.ts` covers setting the reminders of a Plan and the quiet hours of the household.
`agenda.e2e.ts` covers the Agenda in each scope and mode, on a desktop and on a phone. `web-app.e2e.ts` covers the shell, the account menu, Settings and the addresses that moved, and
`calendar-connections.e2e.ts` the Outlook connections in My account, with their calls simulated.

The browser scenario completes onboarding and desktop navigation, exercises
Plan creation and editing at 390px phone width, then covers dated Agenda
notes, private agent conversation history, meal planning and shared list reuse. It
checks that the document does not overflow horizontally at phone width.

The other specs in the job run against the web app with controlled API
responses, so they are not evidence of the composed system:

| Spec | What it exercises |
| --- | --- |
| `administration` | The overview of Administration, its links and a source that cannot be read |
| `agent-skills` | Skill draft submission and independently checked proposals |
| `archived-sections` | Agents, automations, private requests and child chat disclosure |
| `remembered-home-references` | Review and undo a private boiler reference on desktop and phone |
| `calendar-sharing` | Calendar sharing label and per-event override |
| `document-synopsis` | Reading and editing a document description and seeing which pages lack searchable text |
| `family-storage-settings` | Family storage visibility, household name and icon |
| `home-classification` | Home classification review and confirmation in Chats |
| `home-inventory` | Inventory and quantity for one home |
| `home-room-batch` | Moving devices from room cards |
| `homes-management` | Home lifecycle, entity verification and camera image |
| `personal-agent-drafts` | Opening a confirmed personal agent from Chats |

## Development BFF security journey

The separate `development-bff-e2e.yml` workflow starts Aspire with a disposable PostgreSQL resource, the imported Keycloak development realm and the Vite proxy, then runs [`development-bff.e2e.ts`](../src/web/app/e2e/development-bff.e2e.ts). It verifies two mapped identities, session-cookie attributes, same-origin mutation, foreign-Origin rejection, logout revocation of a copied cookie and session expiry. It runs on GitHub-hosted infrastructure.

For a local run, start the AppHost in one terminal with `ASPNETCORE_ENVIRONMENT=Development AppHost__PersistData=false Bff__SessionLifetimeSeconds=30 dotnet run --project src/backend/DomusMind.AppHost/DomusMind.AppHost.csproj --no-launch-profile`. In another terminal, run `E2E_BFF_ENABLED=true BFF_TEST_SESSION_LIFETIME_SECONDS=30 E2E_BASE_URL=http://localhost:61546 npm run test:e2e -- e2e/development-bff.e2e.ts` from `src/web/app`. The AppHost needs Docker and an empty disposable database; `AppHost__PersistData=false` avoids attaching a persistent PostgreSQL volume. The imported Keycloak users and seeded local test account are development-only.

## Published reports and recovery

- Report index: [`/e2e/`](https://juangcarmona.github.io/domusmind/e2e/)
- Stable latest report: [`/e2e/latest/`](https://juangcarmona.github.io/domusmind/e2e/latest/)
- Current run metadata: [`/e2e/latest.json`](https://juangcarmona.github.io/domusmind/e2e/latest.json)
- Dated reports: `/e2e/runs/<run-id>-<commit-sha>/`

Each report records commit and its subject, workflow run, UTC creation time,
duration, and every recorded journey outcome. The run page shows the errors of
failed journeys and a gallery of the screenshots. Passing runs include desktop and phone screenshots inside the
Playwright HTML report. Video and trace are recorded only for failed journeys;
failed runs keep them and remain failed in Actions. A missing or empty test result is
published as `missing-evidence` and cannot make a run green.

Pages retains the 5 newest reports, the last report of each day for 14 days and
the 5 newest reports that did not pass. When the site would exceed 800 MB
(GitHub Pages rejects sites above 1 GB), the oldest passing reports go first. The Actions artifact named
`e2e-report-<run-id>` is the recovery copy and `e2e-evidence-<run-id>` holds the
raw videos and traces; both are kept for 14 days.
The workflow has read-only repository access for browser execution; only the
separate Pages deploy job receives deployment permissions.
