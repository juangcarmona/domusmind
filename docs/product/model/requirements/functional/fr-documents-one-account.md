---
id: FR-DOCUMENTS-ONE-ACCOUNT
type: functional-requirement
title: "One household account for DomusMind and Nextcloud"
status: draft
derived-from:
  - UC-DOCUMENTS-CHOOSE-FOLDERS
verification:
  - scenario: "A new member gets one account and opens both."
  - scenario: "A member loses access to the household; neither opens for them any more, and a phone or computer that was already connected stops too."
  - scenario: "The identity provider is stopped; an administrator still enters Nextcloud with its local account."
uses-terms:
  - TERM-MEMBER
---

## Requirement

Each member MUST use the same household account for DomusMind and Nextcloud, through the household's existing identity provider. DomusMind MUST know which Nextcloud user each member is without asking them to link accounts. Removing a member's access MUST close both, including phones and computers that were already connected.

Nextcloud keeps one local administrator, used only when the identity provider is unavailable. That account is not a household member and does not open anything in DomusMind.

## Rationale

One account is easier for a family, and it lets DomusMind follow who can open each file.
