# DomusMind

**The operating system for the family.** One shared system for plans, tasks, lists, meals, documents and the smart home, with AI built in, on a server you own.

Personal AI agents work for one person. A home has several people, some of them children, with different permissions and a shared life. DomusMind is built for that: everyone sees the same picture, each person sees what they may see, and consequential changes are confirmed by a person.

> DomusMind is for families with someone who can run a server. Setting it up takes technical skill. Using it does not.

[domusmind.org](https://domusmind.org) · [How DomusMind is built](https://juangcarmona.github.io/domusmind/) · [Install](deploy/README.md)

---

## What it does

| Area | What the family gets |
| --- | --- |
| Agenda | Plans, tasks, routines, meals and dated list items by day, week and month, with Outlook calendars alongside |
| Areas | Who takes care of each part of the home |
| Lists and meals | Shared lists, recipes, weekly meal plans and the shopping list they produce |
| Documents and things | Household papers, belongings and their upkeep |

### In preview

| Area | What the family gets |
| --- | --- |
| Telegram | Questions to DomusMind from the family group |
| Agents | Owl answers for the household, with specialists for the Agenda, shopping, papers and homes |
| Smart home | Homes connected through Home Assistant: device states, and actions a person confirms first |
| Models | A local model through Ollama, or any OpenAI-compatible endpoint you choose |

---

## Project status

DomusMind runs in its creator's home. Published versions are pre-releases: there is no stable release yet, so back up before every update. Known gaps are listed in [Risks and Technical Debt](docs/architecture/11-risks-and-technical-debt/README.md).

---

## Run it

DomusMind is a Docker Compose stack: the core with its web app, the agents host, PostgreSQL and an optional local model server. You need Docker, an OIDC sign-in provider with multi-factor authentication and an HTTPS reverse proxy.

Follow the [installation guide](deploy/README.md).

Telegram is optional. Messages to a bot pass through Telegram's servers and are not end-to-end encrypted.

---

## Architecture

DomusMind is a modular monolith in .NET with a React web app and PostgreSQL. Agents run in their own process, hold no household authority and reach the household only through typed tools in the core. Every model call goes through the core.

The architecture is documented in arc42 under [`docs/architecture/`](docs/architecture/README.md), with decisions in [section 09](docs/architecture/09-architecture-decisions/README.md). [`docs/README.md`](docs/README.md) maps where each kind of documentation lives.

---

## Product Definition

The product is defined as code under `docs/product/`, managed with
[ProductShape](https://github.com/juangcarmona/productshape). Browse it as the
Product Snapshot: the [product-snapshot workflow](https://github.com/juangcarmona/domusmind/actions/workflows/product-snapshot.yml)
attaches `domusmind-product-snapshot.html` to each run and links it from the run
summary; it is a static page that opens in any browser. Locally,
`npx @prodshape/cli@0.30.0 graph --format html` writes the same page to
`.product/generated/snapshot.html`.

---

## Contributing

Contributors are welcome: code, design, translations, documentation, or an honest report of what happened when you installed it at home. Open an [issue](https://github.com/juangcarmona/domusmind/issues), and read [`AGENTS.md`](AGENTS.md) for how the repository works.

---

## License

This project is licensed under the **MIT License**.

You are free to:

- use it
- modify it
- distribute it
- build on top of it
- use it commercially

The only requirement is **preserving attribution**.

DomusMind was originally created by [Juan G. Carmona](https://jgcarmona.com) for his own family, and is released as a gift to the world so others can build on it, improve it, and use it to make household life easier.
