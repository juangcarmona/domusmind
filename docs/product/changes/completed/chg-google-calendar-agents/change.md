---
id: CHG-GOOGLE-CALENDAR-AGENTS
type: product-change
title: 'Google calendar agents'
status: applied
base-revision: 'dc556c34c891aa5622d73edad2143a6982ad797e'
unaffected:
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    digest: sha256:c7bab64d6c89114f67398182dca9e7d891664362f42a58f2647232dd7d5da9cb
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-CONNECTED-ENTRY-HOUSEHOLD-TIME
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:74791d5371d1fa1b9292ce039c02bdd2609b54538374747b42791048f879c9ae
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:480d9117f5ac6ec5bd77905cd36f2cb1df6acd4dcf0452aa34fecb7bbedc0faf
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:f6dfcceb0fb72b340d8b88b2b188d4cac7e8a9da0ee03a031fd9b47eec4824a4
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
  - id: SB-AGENDA-REDUCED-WORK-ENTRY
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    digest: sha256:f8285714c683e8641cfb591a597be2d3127dd2beecc12b52ffc5a6ac32b1b0d5
    cause-digest: sha256:d915125e1ec360429c9e447ac7e288dd5bae4faece164215d3f149ea18496300
    reason: Existing web disclosure and conversational audience remain unchanged; Google now follows the same conversational rule with local processing.
operations:
  add: []
  modify:
    - SB-TELEGRAM-DAY-WITH-CALENDARS
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    - FR-GOOGLE-CALENDAR-AGENT-ACCESS
    - SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
  remove: []
---

## Problem

The model excludes synchronized Google calendars from agents while Outlook is readable.

## Intended Product Outcome

Own-day answers cover all connected Google and Outlook accounts; other people retain existing disclosure and failures are reported. Google content only reaches the configured local model.

## Rationale

Owner decision explicitly approved on 1 January 2027 in the F-google task. This decision authorizes this Product Change and application.

## Affected Product Areas

Calendar conversational reads in Chats and Telegram.

## Open Questions

None.

## Product Acceptance

Multiple accounts, other-member privacy, source failures and hosted-model exclusion are explicit.

## Out of Scope

New Google APIs or MCP, provider writes, deployment and scheduled publication.

