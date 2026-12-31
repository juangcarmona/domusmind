# Surface Spec - Settings

## Purpose

Provide the household's low-frequency configuration surface.

Settings answers:

- how people and household preferences are configured
- how personal connection-based integrations are managed
- where status and maintenance actions live when they do not belong in operational surfaces

Settings is where phase 1 Outlook calendar connections are managed. The [Homes design](homes.md) places daily use and house management in the house surface and reserves Settings for Home Assistant connections.

---

## Depends On

- `docs/product/model`
- `docs/design/surface-system.md`
- `docs/product/model`
- `docs/product/model`
- `docs/architecture/03-context-and-scope/README.md`

---

## Entry Points

- account menu → `My account` or `Family settings`
- link from the Agenda of a person when their Outlook has to be connected again
- post-connect or sync-failure recovery link

---

## Role

Settings is the secondary configuration surface.

It is:

- low-frequency
- explicit
- maintenance-oriented
- compact

It is not:

- a dashboard
- the main household coordination surface
- a generic admin back office
- a place to edit temporal data that belongs in Agenda

---

## Shell

Settings uses the standard product shell.

Desktop:

- left navigation rail
- compact page header
- settings section navigation in the page body
- main detail panel
- optional right inspector only for secondary detail

Mobile:

- same product logic
- compact header
- stacked section navigation
- pushed detail sections or bottom sheet for short edits

---

## Information Architecture

Settings is two pages, opened from the account menu. Their sections are tabs, in this order:

| Page | Sections |
| --- | --- |
| **My account** (`/account`) | Profile, which the person edits there; Calendars; Access |
| **Family settings** (`/family-settings`) | Household; People; Telegram; Storage, only for managers; AI models |

The account menu also leads to **Administration** (`/administration`), only for the platform operator, and to **About** (`/about`). Administration is not part of Settings: it holds an Overview, Machines, Automations, Agent changes and Connections. The overview shows what waits for a decision and what needs attention, and only links to the section where the operator acts. For an automation it looks at the last run, so a later run that works clears an earlier one that did not happen.

Addresses of the form `/settings?tab=` lead to the new place of each section. The return from Outlook keeps its address and opens Calendars.

Settings repeats no other surface: Areas has its own, and the devices of a home are managed in Homes.

Settings must not become a dumping ground for unrelated product state.

---

## Default View

My account opens on the profile: who the person is, with the action to edit it. Their calendar connections are one tab away, and must remain scannable without opening deep drill-down first.

---

## Calendar Connections Section

### Purpose

The calendar connections section manages member-scoped external calendar connections.

It answers:

- which Outlook accounts are connected for this person
- which provider calendars are included
- whether sync is healthy
- when sync last succeeded
- what corrective action is available

### Header actions

The section header contains:

- title: `Calendar connections`
- primary action: `Connect Outlook`
- secondary action: `Sync calendars` when more than one connection exists

### Empty state

When no connection exists, show:

- concise explanation that imported Outlook items appear read-only in Agenda
- `Connect Outlook` action

Do not over-explain sync mechanics in the empty state.

### Connection rows

Each connection row should show:

- provider cue: `Outlook`
- account label or email
- selected calendar count or calendar names when compact enough
- horizon summary such as `Next 90 days`
- last sync time
- current status
- actions: `Sync now`, `Edit`, `Disconnect`

Connection states:

- Pending initial sync
- Healthy
- Syncing
- Partial failure
- Failed
- Authorization expired
- Disconnected

Show the failure reason with Failed or Authorization expired. Keep a full reload
within Syncing; Needs attention and Rehydrating are not independent product states.

<!-- pdac:cite id="FR-CALENDAR-SHOW-CONNECTION-STATUS" digest="sha256:fd1c7f73d3248c6b8f4aebb2c7298138d025fdd2c8d4b6bc01114b0dddbfcab5" -->
<!-- pdac:cite id="LC-EXTERNAL-CALENDAR-CONNECTION" digest="sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca" -->

The row should stay dense and readable.
It is not a large settings card.

### Detail / edit state

Selecting `Edit` opens inline detail on desktop or a pushed detail section on mobile.

The edit state contains:

- account label
- provider email
- calendar checklist and each calendar’s family visibility default
- horizon selector: 30 / 90 / 180 / 365 days
- scheduled refresh toggle
- scheduled refresh interval
- last sync summary
- last error summary when present

`Disconnect` is visible but secondary.

---

## Interaction Rules

### Connect Outlook

`Connect Outlook` launches a focused provider-connect flow.

Expected flow:

1. user starts connect from the calendars of My account
2. explain that eligible entries are shared with the household by default, how calendar defaults and event overrides work, and that Outlook-private entries show Busy and time
3. provider auth flow completes
4. user returns to Settings
5. new connection appears with default calendar selected or awaiting configuration
6. user may edit included calendars, family visibility and horizon immediately

### Sync now

`Sync now` is per connection.

Behavior:

- starts manual sync for that connection
- shows in-progress state inline
- updates last sync and status on completion
- surfaces failure inline without leaving Settings

### Sync calendars

`Sync calendars` is the section-level bulk action.

Behavior:

- available when several connections exist
- dispatches one sync per eligible connection
- shows aggregate progress summary at section level
- does not hide per-connection failure state

### Disconnect

Disconnect uses a confirm step.

Confirmation copy must make the outcome explicit:

- imported Outlook items will disappear from Agenda
- native household plans are unaffected

---

## Read Model Expectations

Settings/Profile needs a connection summary model that includes:

- connection identity
- provider label
- account label and email
- selected feed count
- horizon
- refresh interval
- sync status
- last successful sync
- last error summary

Edit state additionally needs:

- available provider calendars
- selected provider calendars
- current window configuration

---

## Cross-Surface Relationship

Settings owns connection setup and maintenance.

Agenda consumes the result.

Rules:

- Agenda may link to Settings when connection setup is missing or auth is stale
- Settings does not become another agenda-like temporal surface
- imported entries are inspected in Agenda, not in Settings

---

## Permissions and Ownership

Phase 1 should keep this simple.

Default rule:

- a member manages their own Outlook connections

If a later household-admin override is introduced, it must be explicit and auditable.
Phase 1 should not normalize one person editing another person's provider credentials.

---

## Mobile Behavior

Mobile Settings keeps the same content in a collapsed form.

Expected behavior:

- section navigation as stacked list or segmented switch
- connection rows remain compact
- edit opens a pushed detail section
- connect flow may hand off to provider auth and return to the same section
- sync feedback appears inline, not as a blocking full-screen flow

---

## Non-Goals

Settings does not handle:

- editing native plans
- browsing imported entries as a calendar surface
- provider write-back
- household-wide admin over all provider credentials in phase 1

---

## Success Criteria

Settings succeeds when:

- a person can connect Outlook without confusion
- connected accounts are understandable at a glance
- sync health and corrective actions are visible
- the section stays dense and low-ceremony
- the user understands that imported Outlook items are read-only in Agenda

## Telegram group configuration

The tab at `/family-settings?tab=telegram` links one private group and lets the bot help in it. It asks for few decisions, in the words of the family.

- **Until the group is linked,** it shows three steps and opens only the pending one: the group, the account of each person, and that everyone is there. The bot proposes the group where it was just added, by its name. Its number is a last resort.
- **After that,** it shows one card for each thing: the group, the help of the bot, the family documents and the daily summary. Each has its state, one sentence and one button. The daily summary appears only when the bot helps.
- **Before a manager turns on the help,** the card says what everyone in the group will be able to ask, and which model processes it.
- **When something stops the bot,** the card says what happened and what to do. It never shows identifiers, revisions or internal names.

Periodic assignments belong to the agents, not here.

<!-- pdac:cite id="FR-TELEGRAM-REPLY" digest="sha256:a59f04e78897e4067fff351849bdd61f9d3cc99969957d72ef613d5e60624799" -->
<!-- pdac:cite id="BR-TELEGRAM-JOB-POLICY" digest="sha256:aa8bb931aeface3221f94880f430b5a060a35b2ce38ccdae6217e69566296e71" -->
