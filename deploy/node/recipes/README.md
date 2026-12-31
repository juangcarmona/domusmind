# Maintenance recipes

A recipe maintains one kind of thing on a machine. The operator sees what it would do, approves it once, and it can run again (`BR-MAINTENANCE-RECIPES`, [ADR-0033](../../../docs/architecture/09-architecture-decisions/ADR-0033-run-reviewed-recipes-and-open-work-on-nodes.md)). The product has only this example. Each installation keeps its own recipes in private.

## What a recipe is

A folder in `/etc/domusmind-recipes/<folder>`, owned by root, without links or other folders:

- `manifest.json`: `name` (lowercase letters, digits and hyphens), `version`, `title`, `maximumChanges` (the most things that one run may change) and, if you want, `notes` (what is new in this version).
- `run`: the program. `run plan` changes nothing. `run apply <plan>` changes only what the plan lists, after it checks each thing again.
- Any other file that the program needs.

Both print one JSON document and end with 0: `{"items": [{"name": "…", "result": "…", "reason": "…"}]}`. The result is `Change` or `Kept` in a plan, and `Changed`, `Kept` or `Failed` in a run. At most 500 items, 300 characters per text and 64 KiB in total. The operator reads the names and reasons, so they must not contain a secret.

When the program is not sure, it keeps the thing and says why.

## Install one

1. Create the account of the node and the account without permissions: `useradd --system --no-create-home domusmind-recipe`.
2. Copy `domusmind-recipe-plan@.service` and `domusmind-recipe-apply@.service` to `/etc/systemd/system/`.
3. Copy the folder of the recipe to `/etc/domusmind-recipes/`, owned by root and not writable by anybody else.
4. Give the recipe its account and folders with a drop-in for each unit, then run `systemctl daemon-reload`.
5. Read its digest: `domusmind-node recipe-digest /etc/domusmind-recipes/<folder>`.
6. Add it to the policy of the node: `recipe-plan` in `readings` and `recipe-apply` in `actions`, both with `recipe` and `digest`. Add `recipe-list` to `readings`.
7. Add its folder to `allowedRecipes` in the polkit rule.
8. Try the plan by hand: `systemctl start domusmind-recipe-plan@<folder>.service` and read `/var/lib/domusmind-recipes/<folder>/plan.json`.

A changed file gives another digest, so the node refuses the recipe. To change one, install the new version in another folder, for example `clean-folders-3`, with the same `name`. The approved version keeps running until the operator approves the new one. Then remove the old folder.
