# What is on today and any day

Technical plan for [#458](https://github.com/juangcarmona/domusmind/issues/458) and [#466](https://github.com/juangcarmona/domusmind/issues/466). Delivery 1 is implemented and not deployed. It follows the approved change [Complete and helpful answers about the Agenda](../../product/changes/completed/chg-agenda-answers/change.md).

## What the member gets

- "Qué toca hoy": everything that is on, with times and people, told by time, by person or as a short account of the day. The agent chooses.
- A reminder of what matters next: early tomorrow, something urgent in the next three days, or the weekend.
- "Qué hay en la agenda", without a day: today.
- "Qué tengo hoy": also all my Outlook calendars. When somebody else asks, or the question is about the whole family, they appear only as busy times.
- If the agents are stopped, the same complete day as a plain list.

## What the bot does today

Read in the code on 23 December 2026, not tried in the family group.

| The member asks | Expected | Today |
| --- | --- | --- |
| Qué hay en la agenda el jueves | Thursday | The next seven days. It does not know weekdays |
| Qué hay hoy por la mañana | Today | Tomorrow. It reads "mañana" as a day |
| Qué toca el 14 de enero | That day | Not understood |
| Qué tiene Vera el jueves | Vera's Thursday | Not understood. It cannot search by person |
| Qué toca hoy, with the agents configured but stopped | The day | "No he podido consultar la Agenda" |

It also leaves out who takes part in a Plan and some repeats of list items that have a due date.

**Baseline.** 13 questions of any kind were answered in the family group from 21 to 23 December. From the message to the first send attempt: median 2.8 s, maximum 4.5 s.

## How it works

DomusMind collects the facts and an agent tells them. The agent never looks for data by itself, so it cannot show what it should not.

1. DomusMind works out the day and the person, checks who is present, and reads that day and the days ahead.
2. It replaces personal calendar entries with busy times **before** anything reaches an agent. Only a question about the asker's own day keeps that person's titles, and only for that day. The scheduled summary never asks for personal calendars, although it shares the same read.
3. The agent writes the answer from those facts, marked as "asked" or "ahead", and returns which facts it used.
4. DomusMind checks the text: every asked entry is there with its exact time and people, and no other time or name appears. Words such as "a primera hora" are welcome beside the exact time. If the check fails, the agent is late or it is stopped, the member gets the plain list.

This is product behaviour and a contract between two parts of DomusMind. Whether the agents run inside the backend or as their own service stays in #445 (A3) and does not change this plan.

## Delivery 1: the complete day (#458)

Estimate: **8**, medium confidence. One pull request.

1. Answer plain Agenda questions without waiting for the agents. *Already required by the accepted definition.*
2. Understand weekdays, "pasado mañana", "14 de enero", "14/1" and "por la mañana". A weekday is its next date, counting today. A question without a day is about today.
3. Ask about oneself or another person, by preferred or full name. If no name or two names match, the bot asks.
4. Show who takes part, and the missing repeats.
5. Read Outlook again when its window falls behind. A delta token keeps the dates of the first read, so days beyond them never arrived.
6. Include personal calendars, one or many: titles when the owner asks about their own day, busy time in every other case. Name any calendar that has stopped updating or does not cover the day.
7. Start the answer with "DomusMind:".

The accepted differences from the web Agenda are finished, archived and private items, and personal calendars as busy time.

## Delivery 2: told by an agent (#466)

Estimate: **8**, low confidence until the first try with the local model. It needs delivery 1.

1. Read the days ahead and mark which facts were asked for.
2. Extend the existing agent route for Agenda answers with people, days ahead and the list of facts used. One shared contract fixture for both sides.
3. Check the text and fall back to the plain list.
4. Test with twenty questions over prepared days, with the model that is really used.

## Evidence

- Phrases above on fixed dates, including a year change and both clock changes.
- PostgreSQL: agents stopped, two calendars, an expired calendar, busy times without titles in the answer **and in what the agent receives**, Juan asking about the whole family, Gema asking after Juan's own answer, a manager asking about a child in Chats and in the group, the daily summary unchanged, a private list excluded, repeated names, and the same day as the web.
- Agent text with an entry removed, a wrong time or an invented name: each one is replaced by the plain list.
- Real group, after deployment: ten questions by the family, compared with the web, and the same timing query.

Proposed limits, **not agreed**: 5 s for the plain list and 15 s when an agent writes it, for 95 of 100 answers. An answer told by an agent will be slower than today's.

## Rollback

Delivery 2 has a switch back to the plain list. Delivery 1 goes back to the previous image. It has no migration, and a calendar read again stays valid. Deployment is a separate decision by the owner.
