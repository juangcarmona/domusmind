---
id: CHG-PLATFORM-AGENTS-AND-OPERATIONS
type: product-change
title: "Agents that remember, help and stay under the family's control"
status: draft
base-revision: 463e228b5559766dfca06d2ec62eee2a14a97c54
operations:
  add:
    - ACT-AGENT-WORKLOAD
    - ACT-PLATFORM-OPERATOR
    - BC-AGENTS
    - BC-KNOWLEDGE
    - BR-AGENT-WORK-IS-GRANTED
    - BR-HOUSEHOLD-CONNECTIONS
    - BR-KNOWLEDGE-CLASSIFICATION
    - BR-MEMORY-IS-NOT-AUTHORITY
    - BR-NO-CIRCULAR-AUTOMATION
    - BR-OWL-SPEAKS
    - BR-PERSONAL-AGENT-LIMITS
    - BR-REMEMBERED-FACTS
    - BR-REMOVAL-SURVIVES-RESTORE
    - BR-SEARCH-ONLY-WITHIN-SCOPE
    - BR-SKILL-ACTIVATION
    - BR-STANDING-PERMISSION
    - BR-STOPPING-AGENTS
    - BR-TRIGGER-IS-NOT-PUBLICATION
    - BR-WEB-LOOKUP
    - FR-AGENT-COLLABORATION
    - FR-AGENT-GRANTS
    - FR-AGENT-MEMORY
    - FR-AGENT-SKILL-CHANGES
    - FR-HOUSEHOLD-KNOWLEDGE
    - FR-PERSONAL-AGENTS
    - FR-REMEMBERED-FACTS
    - FR-RETRIEVAL-READINESS
    - FR-STANDING-PERMISSIONS
    - FR-STOP-AGENTS
    - FR-WEB-LOOKUP
    - FR-WORK-TRIGGERS
    - LC-AGENT-SKILL
    - LC-WORK-TRIGGER
    - QR-AGENTS-HELP-AT-HOME
    - QR-KNOWLEDGE-RELEVANCE
    - TERM-AGENT-MEMORY
    - TERM-AGENT-SKILL
    - TERM-FAMILY-AGENT
    - TERM-HOUSEHOLD-CONTACT
    - TERM-NAMED-AGENT-GRANT
    - TERM-PERSONAL-AGENT
    - TERM-REMEMBERED-FACT
    - TERM-STANDING-PERMISSION
    - TERM-WORK-TRIGGER
    - UC-ASK-WHAT-THE-FAMILY-KNOWS
    - UC-CHANGE-AGENT-SKILL
    - UC-CONTINUE-AGENT-WORK
    - UC-CREATE-PERSONAL-AGENT
    - UC-GIVE-STANDING-PERMISSION
    - UC-GRANT-AGENT-ACCESS
    - UC-MANAGE-REMEMBERED-FACTS
    - UC-MANAGE-WORK-TRIGGER
    - UC-STOP-AGENTS
  modify:
    - BC-CHATS
    - BR-AGENT-INITIATIVE
    - BR-CALENDAR-WHO-PLANS-FOR-WHOM
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - BR-FAMILY-ACTION-CONFIRMATION
    - BR-HOUSEHOLD-CONTENT-PROCESSING
    - BR-TELEGRAM-CONVERSATIONS
    - CON-PRODUCT-CURRENT-SCOPE
    - CON-PRODUCT-NO-MAGIC-AUTOMATION
    - CON-PRODUCT-NON-GOALS
    - FR-SHEPHERD-CHILD-AGENDA
    - FR-TELEGRAM-NOTICES
    - FR-TELEGRAM-REPLY
    - QR-TELEGRAM-PRIVACY
    - SB-NOTICE-PROPOSES
    - TERM-TELEGRAM-ATTRIBUTION
    - TERM-TELEGRAM-GROUP-ANSWER
    - UC-AUTHORIZE-SHEPHERD-CHILD-AGENDA
    - UC-TELEGRAM-ASK
    - UC-TELEGRAM-GIVE-NOTICE
  remove: []
---

## Problem

One person still has to remember everything and tell each tool again. Agents can help only if the family knows what they remember, what they may do alone and how to stop them. The earlier draft covered permissions and schedules for whoever runs the platform. It did not say which agents the family has, what they learn about it, or what the family gets.

## Intended Product Outcome

The family talks to Owl and says things once. Owl passes the work to other animals, each with its own character. They remember what they are told, connect papers, things and people, warn in time, and change nothing that nobody decided. Anyone can see and correct what is remembered, and any adult can stop them.

## Rationale

- **One voice.** The family should not have to know which agent to ask.
- **Say it once, and stay in control.** Remembering without asking saves work. Saying what was remembered, for whom, and how to undo it keeps trust.
- **Private stays private.** Only what is said in the family group belongs to everyone.
- **A yes can last.** An adult can allow a small change for good. Anything that cannot be undone is always asked.
- **Operator rules stay.** Rules on grants, schedules, search and removal come from the Herd and YAKER proposals. The [source map](../../completed/chg-platform-consolidation/source-map.md) gives their origin.

### Owner decisions, 23 December 2026

Quoted answers are verbatim. Where the owner picked an offered option, the option is given. D71 to D74, and then D75 to D77, were recommendations that the owner accepted together. D11, D13 and D16 moved to [homes and platform operation](../chg-homes-and-platform-operation/change.md).

| ID | Question | Answer | What it changed |
| --- | --- | --- | --- |
| D12 | Who activates an improvement that an agent proposes? | "Pues realmente no lo sé, o sea, idealmente me gustaría que fuera algo automático. Es decir, la C. Igual podríamos tener algún tipo de verificador con un score de blast radius de cierta skill y en algún caso concreto pedirle a un operador o en el grupo de familia si eso se aprueba o no." D66 completes it | BR-SKILL-ACTIVATION, LC-AGENT-SKILL |
| D14 | What happens when a scheduled job cannot run? | "si no se puede ejecutar, en el timeout, avisar y decir, oye, no me he podido ejecutar. No me he podido ejecutar por esto. Y podría saber la causa o podría no saber la causa, ¿vale? Y debería ofrecer al usuario la posibilidad de reintentar" | BR-TRIGGER-IS-NOT-PUBLICATION, FR-WORK-TRIGGERS |
| D15 | How far can an adult's grant to an agent go? | Managers can read everything that belongs to a child, and the child knows. Quoted in the platform change | BR-AGENT-WORK-IS-GRANTED |
| D50 | Which agents should the family know? | "A mí siempre me gustó la noción de que son animales. Creo que OWL es el único que debería estar a la vista. Al menos en Telegram. (…) Es un juego bonito, pero lo que no veo es el pastor, el shepherd. O todos animales o ninguno. (…) cada animal tiene cierto tipo de personalidad y eso le caracteriza para hacer cierto tipo de acción." Professions or another idea would also do | TERM-FAMILY-AGENT |
| D51 | Which animal replaces Shepherd? | "me quedo con el elephante, porque nunca olvida" | TERM-FAMILY-AGENT |
| D52 | Where are the other animals seen? | Owl signs everything in Telegram and says who helped when asked. The web app shows them. **This replaces the part of D20 that named the answering agent** | BR-OWL-SPEAKS |
| D53 | How is the family's work shared out? | Two more: Squirrel for meals and shopping, Beaver for things, papers and contacts | TERM-FAMILY-AGENT |
| D54 | And agents that help one person, such as Cricket and Dolphin? | Each adult can have their own, in private | TERM-PERSONAL-AGENT |
| D55 | Who can create an agent? | "en principio cualquiera podría crear su bot". Then: children too, with the same limits as their owner, and parents can see a child's | BR-PERSONAL-AGENT-LIMITS |
| D56 | How does a member talk to a personal agent? | In their private conversation and the web app, where it signs with its own name. Never in the family group | BR-OWL-SPEAKS |
| D57 | Which help without asking matters first? | All four offered: tomorrow, in the afternoon; the week, on Sunday; meals and shopping; papers and due dates. And: "En algún momento tendremos integraciones con sistemas externos, con MCPs, con APIs, búsqueda, navegación web, etc." | BR-AGENT-INITIATIVE |
| D58 | How do agents learn about the family? | They remember and say so, with Undo, and only from what is said to them | BR-REMEMBERED-FACTS |
| D59 | Who can use what they remember? | First, that everything belongs to the family. After hearing that a present mentioned in private could come out in the group: what is private stays private, and only what is said in the family group is for everyone | BR-REMEMBERED-FACTS |
| D60 | How long does it last? | Until it changes or is removed. Temporary things end by themselves, and Owl asks about old ones | BR-REMEMBERED-FACTS |
| D61 | Who can see and change it? | Everyone sees what is the family's. Adults change it, and each member what is about them | BR-REMEMBERED-FACTS |
| D62 | Is there anything it should not keep without asking? | It asks first about health, money, personal problems and arguments. Never passwords | BR-REMEMBERED-FACTS |
| D63 | What should the family be able to ask about its home? | All four offered: everything about a thing, everything about a person, whom we deal with, and what happened and when | FR-HOUSEHOLD-KNOWLEDGE |
| D64 | What does an agent do when it finds a connection? | It connects by itself and can be corrected. It creates something new only after a yes | BR-HOUSEHOLD-CONNECTIONS |
| D65 | What may agents do alone? | Read, organise and prepare, and also what an adult allows for good. Only for what one button can undo. Never doors, money, deleting files or writing to outsiders | BR-STANDING-PERMISSION |
| D66 | What is a small improvement? | One that changes only how an agent understands or explains something, when all it does with it can be undone | BR-SKILL-ACTIVATION |
| D67 | Who can stop the agents? | Any adult stops them, all or one. A manager starts them again. Memory stays, and unfinished work waits for someone | BR-STOPPING-AGENTS |
| D68 | May agents use the internet? | Yes, public pages, without sending the family's data. No buying, booking or forms | BR-WEB-LOOKUP |
| D69 | When does this work at home? | All four offered: nobody repeats things, warnings arrive in time, the whole family uses it, and it answers about the home | QR-AGENTS-HELP-AT-HOME |
| D70 | One draft or two? | Two: agents and memory here, homes and machines apart | The [other draft](../chg-homes-and-platform-operation/change.md) |
| D71 | Does what a member tells Owl alone follow them? | Yes, to their other conversations alone with DomusMind, in Telegram and the web app. Never where somebody else is present | BR-REMEMBERED-FACTS |
| D72 | Who agrees to remember something delicate about somebody else? | The person it is about. For a child, a household manager | BR-REMEMBERED-FACTS |
| D73 | Who adds or changes the family's agents? | A household manager, after seeing what they may read and do | BR-AGENT-WORK-IS-GRANTED |
| D74 | Does "stop everything" include personal agents? | Yes, all of them, until a manager starts the agents again | BR-STOPPING-AGENTS |
| D75 | What does Owl do when two members say different things? | It shows both and asks which one is right | UC-MANAGE-REMEMBERED-FACTS |
| D76 | What happens to a fact that nobody has confirmed for a year? | Owl asks whether it is still true before using it | BR-REMEMBERED-FACTS |
| D77 | Who changes contacts, and who sees them? | Adults change them. A contact is seen by whoever may read the paper it came from | BR-HOUSEHOLD-CONNECTIONS |

## Affected Product Areas

Two new areas: agents, and knowledge and memory. Accepted rules on the family conversation change where Owl speaks, where a standing permission replaces a confirmation, and where a family fact can be used outside the group. A child still gains no power that the child did not have. Tracking: [#448](https://github.com/juangcarmona/domusmind/issues/448), [#449](https://github.com/juangcarmona/domusmind/issues/449), [#450](https://github.com/juangcarmona/domusmind/issues/450) and [#452](https://github.com/juangcarmona/domusmind/issues/452).

The accepted definitions of Herd and YAKER are **not** imported here. Each needs its own Product Change when its code is imported under [#446](https://github.com/juangcarmona/domusmind/issues/446). Still to resolve then: YAKER's CON-INDEPENDENCE, and which artifacts of BC-RETRIEVAL move to BC-KNOWLEDGE.

Before this change is approved, the accepted artifacts that it touches without changing must be listed as unaffected. The validator names them.

## Open Questions

Nothing blocks the review. The draft assumes these details, which the owner has not been asked:

- **Things with a place of their own.** An appointment is proposed for the Agenda and not kept as a remembered fact.
- **While agents are stopped,** an open proposal cannot be accepted. The family group learns who stopped them.
- **Delicate facts told in private about somebody absent** are not remembered. Asking that person would reveal the conversation.
- **Standing permissions** cover shopping, reminders and creating repeated Plans, never cancelling. Those about shared things are visible to every adult.
- **A manager can turn off** the use of the internet.
- **Schedules.** A changed one starts disabled. A late family summary is still skipped without a notice.
- **Searches** may name a town. Without it, "when does the pool open?" has no answer.
- **Skill changes about documents, permissions or children** always wait for a person, however small.
- **Research and machine agents** keep working for whoever runs the platform. They are not family agents.

Not decided: how a remembered fact or agent memory learns that a household record changed ([#448](https://github.com/juangcarmona/domusmind/issues/448)), how the verifier is tested ([#449](https://github.com/juangcarmona/domusmind/issues/449)), and how connections are stored ([#445](https://github.com/juangcarmona/domusmind/issues/445)). A connection to another external system needs its own decision.

**Proposed thresholds.** None is agreed.

| Measure | Baseline | Proposal |
| --- | --- | --- |
| Questions about the home answered correctly, or with "I do not know" | Not measured | 45 of 50 |
| Wrong facts in those 50 | Not measured | At most 1, as for documents |
| Time to stop the agents | Not measured | 5 seconds |
| Time before a job that cannot run gives notice | Not measured | 30 minutes, the limit for family publications |
| Working notes of agents | Trial limit of 30 days | 30 days |
| Right passage in the first five results, Spanish | Not measured | 9 of 10 identifiers, 8 of 10 paraphrases |

Applying the definition builds nothing. Today Shepherd reads a few sensors and the children's agendas, nothing is remembered between conversations, and skills are changed by hand.

## Product Acceptance

- Juan says once in the family group that Juanito does not like fish. A month later, a menu that Ana asks for has none.
- Juan tells Owl in private about a present. The family group never learns it.
- "What do we know about the boiler?" returns the invoice, the guarantee, the last service and the plumber, each with its source.
- Juanito asks the same and is not told about a paper that he cannot open.
- On the afternoon before an excursion, Owl says what is missing and proposes it once.
- Milk is added without asking after an adult allowed it. Coffee is not.
- An adult writes "Owl, stop everything". Nothing more is done, and the dentist reminder still arrives.
- Juanito creates an agent. It cannot do anything that he cannot, and he knows that his parents can see it.
- A search on the internet contains only the public subject that somebody wrote and, if needed, a town.
- Stopping or starting the agents reveals nothing about another member's private work.
- Revoking a grant stops the next read and any unfinished answer. An incomplete handoff is refused.
- A new schedule starts disabled and runs each occurrence at most once. A job that could not run says so and waits for a retry.
- A skill change that widens what an agent reads waits for a person, whatever its results are.
- Content removed after a backup stays unavailable when that backup is restored.
- After a month, the family says that the four results of QR-AGENTS-HELP-AT-HOME are true.

## Out of Scope

- Home devices, cameras, machines, connections and recovery, which are in the [other draft](../chg-homes-and-platform-operation/change.md).
- Buying, booking, forms and messages to people outside the family.
- Learning from what people say to each other.
- Agent councils, missions, incident management and autonomous repair.
- Third-party assistants, and automatic software delivery ([#456](https://github.com/juangcarmona/domusmind/issues/456)).
- Processes, databases and the form of the connections, which belong to [#445](https://github.com/juangcarmona/domusmind/issues/445).
- Approving or applying this change, and building it. Each is a separate decision.
