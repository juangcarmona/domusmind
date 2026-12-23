---
id: UC-DOCUMENTS-CHOOSE-FOLDERS
type: use-case
title: "Choose which folders DomusMind may read"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-WHO-MAY-ASK
  - BR-DOCUMENT-FOLLOWS-ITS-FILE
uses-terms:
  - TERM-KNOWN-FOLDER
  - TERM-DOCUMENT-READINESS
---

## Goal

Let DomusMind know the household's paperwork, and only that.

## Trigger

A household manager opens Documents for the first time, or a member wants to ask about some of their own files.

## Preconditions

The member is signed in with their household account, which also opens Nextcloud.

## Main Flow

1. DomusMind shows the folders that the member may choose: family folders and a child's folders for a manager, and their own personal folders for anyone.
2. The member chooses one or more. DomusMind says who will be able to ask about them, which is who can open them. For a family folder, this choice is also the manager's permission to answer about it, and to save files in it, from Telegram.
3. It starts reading. The screen shows how many files are ready, waiting or could not be read.

## Alternative Flows

- The member stops sharing a folder with DomusMind: its documents are forgotten and the files stay.
- A manager chooses a child's folder: the child is told, and cannot undo it.

## Failure Conditions

- Nextcloud does not answer: nothing changes, and the screen says so.

## Postconditions

New files in those folders become known without any other step.
