---
id: SB-TELEGRAM-DAILY-AGENDA
type: structured-behaviour
title: "The explicitly selected daily Agenda publishes without household writes"
status: active
illustrates:
  - UC-TELEGRAM-PUBLISH
  - BR-TELEGRAM-JOB-POLICY
given:
  - A manager explicitly enabled the household Agenda producer for the paired verified group at 09:00 Europe/Madrid
  - Quiet hours are 22:00 through 08:00 in that job timezone
  - The occurrence has not been handled and current integration scope and audience remain valid
when: That local day's 09:00 occurrence becomes due
then:
  - One active execution uses the durable household and job occurrence identity
  - The approved producer reads only group-shareable information for the household day and produces the result once
  - Authority is rechecked before sending the job-attributed result to the paired group
  - No Plan, Task, List Item or other household record is created or modified
uses-terms:
  - TERM-TELEGRAM-AUTOMATED-PUBLICATION
  - TERM-TELEGRAM-JOB-AUTHORIZATION
---
## Intent

Explicit recurring publication authority replaces a contemporaneous mention, not household decision authority.

## Boundaries

Europe/Madrid is this manager's explicit selection, not an invented timezone for other jobs or households. Transport success is recorded separately from production.
