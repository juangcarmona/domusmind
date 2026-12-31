---
id: ADR-0033
title: Run reviewed recipes and open work on nodes
status: Accepted
date: "2026-12-31"
deciders: [juangcarmona]
---

<!-- markdownlint-disable-next-line MD025 -->
# ADR-0033: Run reviewed recipes and open work on nodes

The owner accepted it on 31 December 2026 with [CHG-MACHINE-MAINTENANCE](../../product/changes/completed/chg-machine-maintenance/change.md). It changes decision 3 of [ADR-0019](ADR-0019-reach-machines-through-an-outbound-node-program.md).

## Context

[ADR-0019](ADR-0019-reach-machines-through-an-outbound-node-program.md) allows a closed list of actions, each confirmed once, and says that model text never supplies commands. The node program runs a coding engine only inside a container that cannot touch the machine. The operator wants maintenance that repeats without a confirmation each time, and an agent that can do a task on the machine itself.

DomusMind is installed by other people on their own machines, so the product cannot contain the machines, paths or recipes of one installation.

## Decision

1. **Three levels, decided on the machine.** Reading, recipe and open work are separate grants in the core and separate entries in the policy of the node. A node without the entry refuses, whatever the core asks.
2. **A recipe is a package of the installation, not of the product.** It has a manifest with its name, version, parameters, limits and the account that runs it, and a program with two operations: `plan`, which changes nothing and returns what it would change and keep, and `apply`, which receives a new plan made at that moment, checks each thing again and changes only what the plan lists. The node makes that plan first and does not start `apply` when it goes over the limit of the manifest or has nothing to do. The product defines the format, checks it and shows an example.
3. **The node pins each recipe by digest.** The administrator of the machine installs the package. The core stores the approval with the digest, machine, limits and schedule. A different digest does not run. Two versions can be installed in two folders, so the approved one keeps running while the new one waits.
4. **A fixed system unit runs each recipe with its own account.** The node program keeps its own account with no access to personal folders. It starts the unit and cannot change it. No recipe runs as root unless the administrator installed its unit that way.
5. **The schedule lives in the core, as other durable work does** ([ADR-0018](ADR-0018-durable-work-in-postgresql.md)). Each occurrence has one identity. A missed one is recorded and not repeated. Stopping all agents also stops the schedules, and only the operator starts them again. The record of a run is removed after 90 days.
6. **Open work runs the engine on the node with a limited account** and separate `investigate` and `change` phases. In the first, the file system is read-only and only the model connection of the core is open. In the second, the engine does not run: the node applies the exact change that the operator confirmed.
7. **What needs more permission is a fixed operation.** It has its own program, checks and policy entry. The account of the engine has no `sudo`.
8. **A network change is guarded on the machine.** The operation saves the earlier configuration, starts a local timer and returns to it unless the node reaches the core again and confirms.
9. **Models stay behind the core** ([ADR-0028](ADR-0028-route-every-model-call-through-the-core.md)), with local processing.

## Alternatives considered

- **Give the engine a normal account and trust its permission prompts.** A log or a file could contain text that the model obeys. The prompt of the engine is not a boundary of the machine.
- **Scripts started by the scheduler of each machine.** It works without DomusMind, but there is no approval, record or single place to stop them.
- **Recipes in the repository of the product.** They would publish the details of one installation and force its choices on the others.
- **SSH from the core.** Rejected in ADR-0019 for reasons that still hold.

## Consequences

- An approved recipe runs only while the core is available. The administrator who needs maintenance without the core keeps a scheduler on the machine.
- The change that the engine proposes must be expressed as files to replace or fixed operations. A task that cannot be expressed that way is explained and not done.
- Each machine needs an administrator once, to install the node, the units and the recipes.
- The confinement of these units needs its own tests on a real machine.

## References

- [Operator agents and remote execution](../05-building-block-view/operator-agents-and-remote-execution.md)

<!-- pdac:cite id="BR-MACHINE-CHANGES" digest="sha256:fbc9f80691b061b67ef6c76dd8f890a4692d476359b110940c9af7374f14f612" -->
<!-- pdac:cite id="BR-MAINTENANCE-RECIPES" digest="sha256:4ba52c5a93b568afe10c61cf02f35ddcfdd30ea00e93078177609b49ada60bfd" -->
<!-- pdac:cite id="BR-OPEN-MACHINE-WORK" digest="sha256:e1d2d9734affb488022f0d96507dbadc480d3c9ead0f617b5cf9546025ef139f" -->
