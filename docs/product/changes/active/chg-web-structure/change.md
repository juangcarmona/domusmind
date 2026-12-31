---
id: CHG-WEB-STRUCTURE
type: product-change
title: Order the web app by what people do and by whom a change affects
status: approved
base-revision: '691c220f'
operations:
  add:
    - FR-WEB-ADMINISTRATION-SURFACE
    - UC-WEB-ADMINISTER-INSTALLATION
    - SB-WEB-ADMINISTRATION-OVERVIEW
    - SB-WEB-ADMINISTRATION-OPERATOR-ONLY
    - SB-WEB-OLD-ADDRESS
  modify:
    - FR-WEB-APP-SHELL
    - FR-WEB-SETTINGS-SURFACE
    - UC-WEB-MANAGE-SETTINGS
    - UC-WEB-MOVE-BETWEEN-SURFACES
    - SB-WEB-SETTINGS-OPENS-ON-PROFILE
    - CON-PRODUCT-SEPARATE-AXES
    - SB-AGENDA-OUTLOOK-EXPIRED
    - SB-WEB-CONNECTION-IS-READABLE
    - FR-WEB-CALENDAR-CONNECTIONS-SECTION
  remove: []
unaffected:
  - id: BC-CALENDAR
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: BC-LISTS
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: BC-MEAL-PLANNING
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: applies-to
    digest: sha256:bb3de4faf9d7ae3434d0db4180f005236ef81bc3ab84875aaa364e97ac3e66bd
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: BC-RESPONSIBILITIES
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: applies-to
    digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: BC-TASKS
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: QR-WEB-CONTENT-OVER-CHROME
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: applies-to
    digest: sha256:2c69639ca2b2671411675f4b9c68fef916c646f7ab3c3d45b6d5514629aca541
    cause-digest: sha256:d97db2fb67a8ffd8de1b6aa42d1f83441497e4233bef5810e4e278b02a2f5b12
    reason: "Settings is split into two entries. What this artifact requires of its sections stays."
  - id: QR-WEB-MOBILE-SAME-PRODUCT
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: applies-to
    digest: sha256:0b38079d5c55a3bcc863ca9b9903dc959910db3df187576c9c9522546b605047
    cause-digest: sha256:d97db2fb67a8ffd8de1b6aa42d1f83441497e4233bef5810e4e278b02a2f5b12
    reason: "Settings is split into two entries. What this artifact requires of its sections stays."
  - id: QR-WEB-MOBILE-SAME-PRODUCT
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: applies-to
    digest: sha256:0b38079d5c55a3bcc863ca9b9903dc959910db3df187576c9c9522546b605047
    cause-digest: sha256:4c4b77ce797aa0c39778f9aa3064dfbc1ff0d1c2c963d45a33900cb1a7ad9bf8
    reason: "Only an alternative flow about old addresses is added. Moving between surfaces works the same."
  - id: FR-WEB-LOCAL-CAPTURE
    cause: CON-PRODUCT-SEPARATE-AXES
    relationship: derived-from
    digest: sha256:e859e8e8e458c11a0675afe3b1fee41563e0dc16781b088a249e4cd7c6c0d814
    cause-digest: sha256:52907608cc98a5b9cdc0a9ecbf43c840741d24e8661c610c28bc77560295741f
    reason: "The constraint gains a row for Administration. The axes that this artifact owns stay."
  - id: FR-WEB-CONFIRM-DISCONNECT
    cause: UC-WEB-MANAGE-SETTINGS
    relationship: derived-from
    digest: sha256:1cbeb290a7623298a0504c813901a94e5f7e4d678de0dd33b13e9b659f85d640
    cause-digest: sha256:d97db2fb67a8ffd8de1b6aa42d1f83441497e4233bef5810e4e278b02a2f5b12
    reason: "Settings is split into two entries. What this artifact requires of its sections stays."
  - id: SB-WEB-CAPTURE-STAYS-LOCAL
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: illustrates
    digest: sha256:3f49fc180cfdf0cb39ecdc1d212fa384d384ac176b7bd6bedcf675ac995637b8
    cause-digest: sha256:4c4b77ce797aa0c39778f9aa3064dfbc1ff0d1c2c963d45a33900cb1a7ad9bf8
    reason: "Only an alternative flow about old addresses is added. Moving between surfaces works the same."
  - id: SB-WEB-NAVIGATE-AGENDA-TO-LISTS
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: illustrates
    digest: sha256:303e18c78fda63501c895e2f4a6363ee25af876e7578457fe19099932cd9a6fc
    cause-digest: sha256:4c4b77ce797aa0c39778f9aa3064dfbc1ff0d1c2c963d45a33900cb1a7ad9bf8
    reason: "Only an alternative flow about old addresses is added. Moving between surfaces works the same."
  - id: SB-WEB-PHONE-NAVIGATION
    cause: UC-WEB-MOVE-BETWEEN-SURFACES
    relationship: illustrates
    digest: sha256:7c759593a447edd1f161cd84840fa7e2661145b02020e2d163da54b5e23b4697
    cause-digest: sha256:4c4b77ce797aa0c39778f9aa3064dfbc1ff0d1c2c963d45a33900cb1a7ad9bf8
    reason: "Only an alternative flow about old addresses is added. Moving between surfaces works the same."
---

## Problem

The navigation is a flat list of up to ten entries. Settings has seven sections that mix what belongs to one person, to the family and to the installation. Automations appear in Agents and in Settings. A person sees who they are in one section and edits it in another. Members see sections that only the platform operator can use. What the operator does with machines and agents has no place of its own.

## Intended Product Outcome

- The navigation has eight entries: Agenda and Chats first, then **Family** (Lists, Meals, Areas) and **Home and documents** (Homes, Inventory, Documents). Agents is a section of Chats and Recipes a section of Meals.
- The account menu separates **My account**, **Family settings**, **Administration** and **About**.
- Administration is the operator's control post: overview, machines, automations, agent changes and connections.

## Rationale

The owner approved this structure on 31 December 2026, after reviewing a clickable mock-up. The menu follows what people do. The account menu follows whom a change affects: me, my family or the installation. A family space and a personal space were rejected, because Agenda and Documents hold shared and private content at the same time.

## Affected Product Areas

The shell and its navigation, Settings, Chats, Agents, Meals, Homes and the work of the platform operator.

## Open Questions

None.

## Product Acceptance

- Each surface and each section has one place, and the model says which.
- A reader can tell what a member, a manager and the operator find in the account menu.
- No permission, confirmation or privacy rule changed.

## Out of Scope

- Permissions, including one definition of operator for the whole platform (#568).
- Maintenance recipes for machines, an integration catalogue, MCP servers and an activity history. Each needs its own change; the first three would extend Machines and Connections.
- The rules for homes. BR-HOME-ACCESS and FR-HOME-READINGS say that Settings lists the devices of a home. The list is already in the management of each home, and FR-WEB-SETTINGS-SURFACE now says so. CHG-HOME-DEVICE-CLASSIFICATION is changing FR-HOME-READINGS and can correct the wording.
- Visual design, implementation and delivery.
