# What is on today and any day

Technical plan for [#458](https://github.com/juangcarmona/domusmind/issues/458). It is not implemented. Governing definition: BR-DIRECT-READS-WITHOUT-AGENTS, FR-TELEGRAM-REPLY, UC-TELEGRAM-ASK, TERM-TELEGRAM-ATTRIBUTION, BR-AGENDA-MEMBER-SCOPE-PLANS and [ADR-0025](../../architecture/09-architecture-decisions/ADR-0025-keep-one-telegram-receiver-and-store-conversations.md).

**Estimate: 5**, medium confidence. All the work is in DomusMind; Herd does not change.

## What happens today

Checked in the code on 23 December 2026.

| Question or need | Result |
| --- | --- |
| "Qué toca hoy", with the agents running | DomusMind works out the day itself, then asks Herd for the same day and discards Herd's answer except to compare it ([`TelegramOwlAgenda.cs`](../../../src/backend/DomusMind.Infrastructure/Integrations/Telegram/TelegramOwlAgenda.cs)) |
| The same question, when Owl is configured but stopped | "No he podido consultar la Agenda". The accepted rule requires an answer |
| "Qué hay en la agenda el jueves" | The next seven days, not Thursday |
| "Qué toca el 14 de enero" | Not recognised. It goes to the change flow or asks for a clearer question |
| "Qué hay hoy por la mañana" | Tomorrow, because "mañana" is read as a day |
| "Qué tiene Vera el jueves" | Not recognised. There is no filter by person |
| Who takes part in a Plan | Not shown |
| A list item with a due date that also repeats | Its repeats are missing. The lists specification includes them |
| First words of the answer | The person who asked, then the producer. The definition puts the agent, or DomusMind, first |

**Baseline.** 13 questions were answered in the family group from 21 to 23 December, all confirmed. From the message to the first send attempt: median 2.8 s, maximum 4.5 s. This covers every kind of read, because the kind is not stored, and Telegram times have one-second precision.

## Changes

1. **Answer without agents.** Remove `TelegramOwlAgenda` and its registration, so every plain Agenda question goes to the direct read. Shopping topics in Herd are not affected: an Agenda read never changes the current list. Replace the test `Household_agenda_requires_a_valid_Rooster_proposal_for_the_admitted_day` with one that stops Herd and still gets the day.
2. **Understand days.** In [`TelegramQuestion.cs`](../../../src/backend/DomusMind.Application/Features/Chats/Telegram/TelegramQuestion.cs), move day reading to its own small type, which #459 can reuse:
   - weekdays, "pasado mañana", "ayer", "14 de enero" and "14/1";
   - "por la mañana" and "de la mañana" never mean tomorrow;
   - a weekday is its next date, counting today; a date without a year is its next occurrence;
   - an impossible date is asked about. The answer always shows the full date, so a wrong guess is visible.
3. **Ask about a person.** "Qué tiene Vera el jueves" and "qué tengo hoy" show that person's Plans, tasks and routines, plus household Plans without participants. Names match the preferred or full name of current members. No match or two matches: the bot asks.
4. **Show who.** Add participants to Plans in the shared projection, using preferred names everywhere. "Miembro a miembro" groups the day by person, shows each person once and says who is free. Household entries appear once, apart.
5. **Same content as the web.** Add the missing repeats. A test builds one household and compares the bot's day with the weekly grid.
6. **Name first.** Direct answers start with "DomusMind:".

The scheduled summary uses the same day view, so it also gains participants. Personal external calendars stay out, and the answer says so.

## Accepted differences from the web

The bot omits what is finished, archived, private or from a personal external calendar. It reads list reminders in the household's time zone; the weekly grid uses UTC, so a reminder near midnight can fall on another day there. That web defect is outside this slice.

## Evidence

- Unit tests for each phrase above, on fixed dates that include a year change and both clock changes.
- PostgreSQL tests: Herd stopped, person filter, repeated name, free member, repeats, private list excluded, and parity with the weekly grid.
- Regression: shopping, document and change requests still take their own path.
- Real group, after deployment: ten questions by the family, compared with the web, and the same timing query. Target, **not yet agreed**: 5 s for 95 of 100 answers.

## Delivery

One pull request, with an OpenSpec change that updates the Telegram specification and removes its attribution drift marker. No migration and no new setting. Rollback is the previous image. Deployment is a separate decision by the owner.

**Order:** changes 1 and 2 already improve daily use and can be reviewed first in the same pull request; 3 to 6 follow.
