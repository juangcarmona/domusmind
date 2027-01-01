---
id: CHG-CHILD-LIMITS
type: product-change
title: What children can add, finish, delete or cancel
status: draft
base-revision: '50f44abe15dade2c590bb6241f4e09e4cc942d8f'
operations:
  add:
    - BR-CHILD-LIMITS
  modify:
    - UC-LISTS-DELETE-LIST
    - UC-LISTS-REMOVE-ITEM
    - UC-TASKS-CANCEL-TASK
    - UC-TASKS-DELETE-ROUTINE
    - FR-TELEGRAM-HOUSEHOLD-ACTIONS
    - FR-LISTS-DELETE-LIST
    - FR-LISTS-REMOVE-ITEM
    - FR-TASKS-CANCEL-TASK
    - FR-TASKS-DELETE-ROUTINE
  remove: []
unaffected:
  - id: BC-LISTS
    cause: BR-CHILD-LIMITS
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:499619303b096c31e126a831ca00eb09ede18b8d9c0c55f3bfc309eb9418882a
    reason: Lists already checks permissions for direct requests and conversational changes. The rule specifies who may remove an entry within that boundary.
  - id: BC-RESPONSIBILITIES
    cause: BR-CHILD-LIMITS
    relationship: applies-to
    digest: sha256:c960605b0a6dcebd6e95fd0cfb817d1e21b0348d2ef69ecee3c3b24e4536c6d7
    cause-digest: sha256:499619303b096c31e126a831ca00eb09ede18b8d9c0c55f3bfc309eb9418882a
    reason: Members may create Areas and choose an Owner. Starting work there still leaves execution to Tasks or Lists.
  - id: BC-TASKS
    cause: BR-CHILD-LIMITS
    relationship: applies-to
    digest: sha256:30abcef1a1eaa3f38dfcb0ada4d54bb3a4f83b4b9c50f1ae3d68b0faa4f835d3
    cause-digest: sha256:499619303b096c31e126a831ca00eb09ede18b8d9c0c55f3bfc309eb9418882a
    reason: Tasks still owns cancellation and routine deletion. The distinction between an assignee and a creator leaves that responsibility intact.
  - id: SB-LISTS-DELETE
    cause: UC-LISTS-DELETE-LIST
    relationship: illustrates
    digest: sha256:15324945d2c611f22a2e399e76175a9cb63f89315d8e3e54eb5b680cee358e2b
    cause-digest: sha256:79be9bf853f3226f59512e4c8296af3fd9608c747feef1a0dcf7263d0f5734c6
    reason: The example covers a permitted deletion. The list and all its items disappear together.
  - id: SB-LISTS-REMOVE-DATED-ITEM
    cause: UC-LISTS-REMOVE-ITEM
    relationship: illustrates
    digest: sha256:4442edd8e796c9f1856ce5e901174968915b83c88ff80249c50fdcb1b2126c3e
    cause-digest: sha256:0828ea61786cbe0c196c34263d3b5961cdcd35653dde5dd6aa9f4cfcc634a0ae
    reason: Once a member removes an item they may remove, it still disappears from the Agenda.
  - id: SB-LISTS-REMOVE-ITEM
    cause: UC-LISTS-REMOVE-ITEM
    relationship: illustrates
    digest: sha256:c3f9ff2377c28efb75b99aca195cc104e1df62f2e6c8d8c8a18a158023bb7ba0
    cause-digest: sha256:0828ea61786cbe0c196c34263d3b5961cdcd35653dde5dd6aa9f4cfcc634a0ae
    reason: A permitted removal still leaves the other items intact.
  - id: SB-TASKS-CANCEL-COMPLETED-REJECTED
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:39a82947223d2619dfe0843efad64280ebd9f24a6b60b6d9a30b54a7faca3111
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: A completed task stays closed even for its creator.
  - id: SB-TASKS-CANCEL-TASK
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:b303095cc87548586f3adf3ecf9a84d66899780ecd2a219b639e7ad65ad02a38
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: A permitted cancellation still takes a pending task out of active work.
  - id: SB-TASKS-CANCEL-TWICE-REJECTED
    cause: UC-TASKS-CANCEL-TASK
    relationship: illustrates
    digest: sha256:c57195479865c3c8011e543afed3ff920397c99af7a2092a9d31baf134d27fa0
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: Nobody can cancel the same task twice, including its creator.
  - id: SB-TASKS-DELETE-ROUTINE
    cause: UC-TASKS-DELETE-ROUTINE
    relationship: illustrates
    digest: sha256:0da657cb75e794044cc649ad44c6e664ec1a5469f4308afc6057d3e579db8126
    cause-digest: sha256:2ae68d4122eabf9e386faa944135542b0f4fb8fb83b3b5c875dea502b1a0864e
    reason: Deleting an active routine with permission still removes it from the Agenda.
  - id: LC-LIST
    cause: UC-LISTS-DELETE-LIST
    relationship: transitions[].realized-by
    digest: sha256:9bdff3763e9281f8aabe169bd3b49334d73def754f2a19677409ac7144513a8d
    cause-digest: sha256:79be9bf853f3226f59512e4c8296af3fd9608c747feef1a0dcf7263d0f5734c6
    reason: An authorized deletion still takes an active or archived list to Deleted. A refusal makes no transition.
  - id: LC-TASK
    cause: UC-TASKS-CANCEL-TASK
    relationship: transitions[].realized-by
    digest: sha256:06808e1becbd5246d9fb4c42fcdc4c2e837f292c73834d05b883a9b270ee0de7
    cause-digest: sha256:799f02c7f1b9e606b30b69f296e8f6fae81d9e9e9a8c8903ba60fa4ab4bc142d
    reason: Only a pending task can move to Cancelled. The use case checks permission before that transition.
  - id: LC-ROUTINE
    cause: UC-TASKS-DELETE-ROUTINE
    relationship: transitions[].realized-by
    digest: sha256:541ee42267ff58eb2c4a27d0189c4108c12607c65eb5e8fce4ddd0fba0efc9ac
    cause-digest: sha256:2ae68d4122eabf9e386faa944135542b0f4fb8fb83b3b5c875dea502b1a0864e
    reason: A permitted deletion still takes an active or paused routine to Removed. A refusal leaves the routine in its current state.
---

## Problem

The list and task rules let a household member remove work without distinguishing who started it. The Telegram requirement also speaks of acting only for oneself, which makes it unclear whether children can help with shared shopping.

The current records lack a creator field. A list (SharedList) has a creation time. A list item (ListItem) can record who last updated it. A task (HouseholdTask) can name an assignee, a routine (Routine) can name the people it is for and an Area (ResponsibilityDomain) can name an Owner and Support. None of those facts tells the family who made the entry.

## Intended Product Outcome

Decision D4 of 1 January 2027 ([#739](https://github.com/juangcarmona/domusmind/issues/739)) gives children a way to help with shared work. BR-CHILD-LIMITS sets the same limit on removal in the app and in conversations. The questions below need decisions before approval.

## Rationale

A child who buys the bread can tick it off even if a parent put it on the list. The parent can still see what was bought.

## Affected Product Areas

Lists and their items, tasks, routines and work started from an Area. Shopping requests in Telegram and Chats follow the same permissions. Areas support archiving and restoring, with no permanent deletion. A routine projects dates onto the Agenda without a completion action.

## Open Questions

- **Old entries.** When nobody knows who added something, should only an adult be able to delete or cancel it, or should an adult be able to name the original creator so that child can do it? Recommend adult-only removal while the creator is unknown. Children can still check items and finish tasks.
- **Shared lists.** If a child started a list and someone else added an item, can the child delete the whole list, or must every item also be theirs? Recommend checking every item. Deleting the list takes all the items with it.
- **Putting things away.** Can a child archive any list or Area and pause any routine as today, or only ones they created? Recommend keeping the current permissions. These actions keep the work, although archiving an Area removes its links even after restoration.

## Product Acceptance

- A child starts a list, adds an item to a sibling's active list and checks and unchecks an item a parent added. The child can remove their own item, but the parent's item stays when the child tries to remove it, including by asking in Telegram or Chats.
- A child can delete an empty list they created, even after archiving it. A sibling cannot delete it. Neither can add items to it while archived.
- A child creates an Area and starts a task and routine there. The Area's Owner is preselected for the task. Reassigning it leaves the child's right to cancel it while pending intact. On a separate task, the child can mark a parent's work done but cannot cancel it. A finished task stays finished.
- A child can delete their own active or paused routine. A routine created by another member stays even when the child is the only person it is for.
- The server refuses a forbidden request even when sent directly. A request to remove two products together leaves both in place if the child may remove only one.

## Out of Scope

Plan permissions, list privacy, new routine actions, implementation and rollout.
