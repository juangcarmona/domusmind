Status: Canonical
Audience: Product / Design / Engineering / Marketing
Scope: V1 with future-direction notes
Owns: Public-site messaging, homepage structure, CTA hierarchy, proof blocks, SEO themes, and copy guardrails
Depends on: docs/product/model, docs/product/model
Replaces: docs/01_principles/homepage-content-contract.md, website and copy sections from docs/00_vision/domusmind-public-marketing-foundation.md

# DomusMind - Public Site

This document is the canonical public-site file for DomusMind.

It is the only product document that should speak explicitly in website, copy, conversion, and SEO terms.

It translates the product definition in [strategy.md](strategy.md) into public-site rules.

It must not redefine the product.

---

# Positioning

DomusMind is **the operating system for the family**: one shared system for plans, tasks, lists, meals, documents and the smart home, with AI built in, on a server the family owns.

It is not for everyone. One person at home can run a server; the rest of the family only uses it. The site speaks to both and says so plainly:

- The person who installs it wants honest requirements, privacy and control.
- The family wants less to remember and less to chase.

Family conversation happens in the family's Telegram group. Do not call Telegram private or end-to-end encrypted: messages to a bot pass through Telegram's servers.

Agents, Telegram and the smart home are shown as a preview until a release supports them. Do not promise setup in minutes, open registration or a hosted service.

---

# Homepage Structure

The homepage should follow a fixed narrative order:

1. Hero
2. Reality
3. Breakdown
4. The Shift
5. What You See
6. How It Works
7. What Exists Today
8. Run DomusMind

Each section must reinforce one invariant:

> The house stops depending on one person's memory.

Section intent:

- Hero: the positioning and what it brings together.
- Reality: make the visitor feel this is exactly their household.
- Breakdown: explain why fragmented tools fail.
- The Shift: introduce DomusMind as the shared household system.
- What You See: make the product visible through Agenda in its day and week states.
- How It Works: explain the operating flow without technical language.
- What Exists Today: what the current build does, with previews labelled as previews.
- Run DomusMind: send the person who installs it to the requirements and the install guide.

---

# Homepage Content Blocks

The homepage should be composable from a small set of concrete blocks:

- Headline: the positioning, in one line.
- Support line: describe the shared-system shift in plain language.
- 3 proof bullets: show what the household gets immediately.
- CTA pair: one primary action and one secondary action.
- Screenshot caption rules: each image proves one household outcome only.

Recommended proof bullets:

- One shared picture of what matters and who takes care of it.
- AI agents that work for the whole family, not for one person.
- Your server, your data, your rules.

Recommended CTA pair:

- Primary: Run it at home
- Secondary: See how it works

Screenshot caption rules:

- one caption, one idea
- describe the household outcome, not the UI widget
- prefer Agenda day, Agenda week, routines, and shared visibility examples
- avoid feature inventory language

---

# Hero Rules

The hero must use three lines of meaning:

- what it is
- what it brings together
- why it is yours

Recommended default hero:

Headline:

**The operating system for your family.**

Support line:

Plans, tasks, lists, meals, documents and the smart home in one shared system. With AI built in, in the Telegram group your family already uses, on a server you own.

Hero rules:

- lead with the ambition; the Reality section that follows makes the lived problem visible
- keep language concrete and household-facing
- make the shared-system shift explicit
- "operating system" is the one software term allowed; explain it at once with household things
- show the outcome in practical terms, not aspiration alone

---

# CTA Hierarchy

Primary CTAs:

- Run it at home
- Open the install guide

Secondary CTAs:

- See how it works
- Follow the project

Avoid weak CTA language:

- Learn more
- Discover more
- Submit
- Continue

Primary conversion:

- install DomusMind

Secondary conversions:

- follow the project
- share with a partner or family member
- support the product direction

---

# Proof Blocks

Early proof should focus on concrete credibility rather than generic social proof.

Preferred proof types:

- concrete household examples
- annotated screenshots
- before and after scenarios
- clear explanation of what the product replaces

Recommended screenshot narrative:

- Agenda day view: what matters today
- Agenda week view: see the whole week clearly
- Routine visibility: know what repeats and who owns it
- Shared household view: one place, shared clarity

Useful scenario blocks:

- family week coordination
- one person carries the mental load
- routine work keeps becoming friction
- today needs to make sense fast

---

# SEO Themes

Public content should cluster around five themes:

## Mental Load

Search intent:

- mental load in relationships
- invisible labor at home
- one partner remembers everything
- household management stress

Angle:

DomusMind as the practical system that makes household coordination visible and shared.

## Family Scheduling

Search intent:

- family schedule app
- shared family calendar alternative
- how to organize kids activities
- family week planner

Angle:

DomusMind as a shared household timeline, not just a calendar.

## Routine Coordination

Search intent:

- chore app for families
- how to divide chores fairly
- recurring chores for couples
- household chore rotation

Angle:

DomusMind as a way to make recurring household work visible, reusable, and shared.

## Household Organization

Search intent:

- how to organize home life
- household management system
- family planning app
- home operations app

Angle:

DomusMind as a household coordination system, not another fragmented tool.

## Shared Visibility

Search intent:

- how to stop reminding my partner
- shared household responsibilities app
- family command center app
- family dashboard alternative

Angle:

DomusMind as one shared reality for plans, routines, tasks, lists, and areas.

---

# Copy Guardrails

Public copy must:

- use concrete household situations
- use short, human language
- lead with the positioning, then pain and outcome
- make the reader feel seen quickly
- show the product through daily examples
- stay understandable within seconds
- keep claims aligned with real product behavior

Public copy must not:

- explain the architecture outside the install page
- sound like documentation
- sound like B2B SaaS software
- promise AI magic the product cannot deliver
- use broad lifestyle language such as organize your life
- rely on negation without a positive product definition
- invent features outside the real system scope

Approved public-language anchors include:

- household
- people
- plans
- routines
- tasks
- lists
- areas
- today
- who owns what
- what matters
- what needs attention

Avoid architecture-facing wording in public copy.

Outside the install page, every public sentence should pass this test:

1. Would a tired parent or overloaded partner understand it immediately?
2. Does it sound like home life rather than software design?
3. Does it make the pain visible?
4. Does it make the outcome desirable?
5. Can the product actually deliver it?

## Localized Family Examples

| Country      | Family Name                 | Parents                           | Children      | Pets                     |
| ------------ | --------------------------- | --------------------------------- | ------------- | ------------------------ |
| 🇪🇸 Spain   | **Familia García Martínez** | David García + Laura Martínez     | Hugo, Martina | Luna (dog), Coco (cat)   |
| 🇬🇧 UK      | **The Smith Family**        | James Smith + Sarah Smith         | Noah, Olivia  | Bella (dog)              |
| 🇫🇷 France  | **Famille Martin**          | Nicolas Martin + Camille Martin   | Gabriel, Emma | Nala (dog), Tigrou (cat) |
| 🇩🇪 Germany | **Familie Müller**          | Michael Müller + Anna Müller      | Noah, Emilia  | Luna (cat)               |
| 🇮🇹 Italy   | **Famiglia Rossi**          | Marco Rossi + Giulia Rossi        | Leonardo      | Leo (dog), Mia (cat)     |
| 🇯🇵 Japan   | **田中家 (Tanaka-ke)**         | Takashi Tanaka + Yuki Tanaka      | Haruto        | Momo (dog)               |
| 🇨🇳 China   | **李家 (Li Jiā)**             | Wei Li + Li Li                    | Yuchen        | *(no pet typical)*       |
| 🇺🇸 USA     | **The Johnson Family**      | Michael Johnson + Jessica Johnson | Liam, Olivia  | Max (dog), Luna (dog)    |
