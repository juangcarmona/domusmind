---
id: UC-TASKS-CHANGE-DETAILS
type: use-case
title: "Change the description or the Area of a task"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-TASKS
governed-by:
  - BR-TASKS-CLOSED-TASK-FINAL
  - BR-TASKS-AREA-CATEGORISES-ONLY
uses-terms:
  - TERM-TASK
  - TERM-AREA
---

## Goal

Say better what the work is, or where it belongs, after the task was created.

## Trigger

A person opens a pending task, and its description or its Area is missing or wrong.

## Preconditions

The task is pending.

## Main Flow

1. The person changes the description, the Area, or both.
2. The product saves them. The rest of the task stays as it was.

## Alternative Flows

- The person removes the description or the Area: the task has none.

## Failure Conditions

- The task is completed or cancelled: the change is refused.
- The Area is archived, or belongs to another household: the change is refused.

## Postconditions

The task shows the new description and Area.
