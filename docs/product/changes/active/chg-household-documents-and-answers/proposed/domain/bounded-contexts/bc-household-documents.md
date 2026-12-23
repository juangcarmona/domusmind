---
id: BC-HOUSEHOLD-DOCUMENTS
type: bounded-context
title: "Household Documents"
status: draft
---

## Responsibility

Understands the household's files: which ones DomusMind may read, how far it has read them, and answers that cite them. It does not own the files.

## Language

The **household files** live in Nextcloud. A **known folder** is one that DomusMind may read. A **document** is a file in a known folder. Its **readiness** says how much of it can support an answer. An **evidence citation** links a fact to its page or place in the file.

## Boundaries

- Nextcloud owns the files, their folders, their versions, their bin and who they are shared with. DomusMind keeps no second set of permissions for files.
- DomusMind owns the choice of known folders, what it has read from them, and its answers. What it has read can always be made again from the files.
- Only household members reach the files, at home or through the household's private network. They are not published on the internet or shared with other people.
- Photo and video collections, and personal folders that nobody chose, stay unknown to DomusMind.
- A document never creates a Plan, Task or List Item by itself.

## External Relationships

- Household and Members supplies who belongs to the household and who is a child.
- Household Assets shows the documents that are about an Asset. That grants no access to the file, and removing the connection does not touch it.
- The knowledge engine holds passages of documents and never decides who may read them.
- Calendar owns any Plan that a member accepts from a date in a document.
