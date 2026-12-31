# Agent instructions

DomusMind is one product in one repository. These instructions say where the truth lives and how to work; they do not restate it. When a document and these instructions disagree, the document wins.

## Where the truth lives

Start at [`docs/README.md`](docs/README.md), which maps every kind of document.

- **What the product does:** the product model in `docs/product/model/`. It changes only through a Product Change in `docs/product/changes/`.
- **How it is built:** the arc42 architecture in [`docs/architecture/`](docs/architecture/README.md). Decisions are the ADRs in [`docs/architecture/09-architecture-decisions/`](docs/architecture/09-architecture-decisions/README.md); only `Accepted` records bind a change. Read the ADRs that cover the code you touch before changing it.
- **Behaviour:** the Structured Behaviours of the product model, with the tests that cite them. The repository keeps no permanent specs: `openspec/specs/` is gone (#612).
- **Visual design:** [`docs/design/`](docs/design/README.md); `surface-system.md` and its palette are canonical.
- **Checks, CI and releases:** [`docs/devops.md`](docs/devops.md).
- **Planning:** epic [#442](https://github.com/juangcarmona/domusmind/issues/442) and its issues. Its current state, owner decisions and work queue are in [`docs/engineering/epic-442-handoff.md`](docs/engineering/epic-442-handoff.md).

Lighthouse profiles in `docs/profiles/` are engineering guidance; they do not override the product model, an accepted ADR or the surface system.

## How to work

- Read the governing documents first and name them in your change.
- This is a product that anyone can install, in a public repository. Never write a detail of one installation in it, nor in an issue, a pull request or a commit: names of machines, places or bots, addresses, network layout, accounts. Use invented names and `192.0.2.x`. The plan and the data of an installation live in its private repository.
- Use the product model's terms. Do not invent business rules: when the documents are silent, stop and report the gap.
- When behaviour or architecture changes, update the owning document (Product Change, arc42 section or ADR) instead of adding a parallel explanation.
- An OpenSpec change lives while its issue is open. Its last task moves what is worth keeping to the product model, the architecture or an issue, and deletes the folder. Do not archive it.
- Keep changes small and verify the affected paths. Do not report work as done until its checks have run and passed.
- Fix code that breaks an architecture analyzer or test rather than suppressing it. A suppression needs a reason, an owner and a review date.
- ProductShape, OpenSpec and ArcShape own their generated files: regenerate them through their CLIs, never edit them by hand. Provider-managed agent integrations keep their manifests; update them with the provider's command.

## Authority

Lighthouse's worker workflows need operator provisioning and explicit owner authorization. Do not enable automation, register runners, change provider settings, merge or deploy without the applicable approval. Draft proposals, current code and model output never redefine product intent or expand authority. The worker harness checkout belongs in `.lighthouse-harness/`; DomusMind owns `tools/`.
