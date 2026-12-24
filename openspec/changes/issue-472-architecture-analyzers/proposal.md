# Proposal

<!-- pdac-scope: none reason="Engineering guardrails governed by accepted ADR-0024; no product behaviour changes." -->

## Why

The rules in `AGENTS.md` and the accepted ADRs are checked only by review. As the core gains modules (ADR-0023) and agents write more code, review alone lets them erode. ADR-0024 decides that the build enforces them.

## What Changes

- Add `DomusMind.ArchitectureAnalyzers`: Roslyn analyzers with stable rule IDs, attached to every backend project and failing the build.
- Add `DomusMind.ArchitectureTests`: tests for what an analyzer cannot see.
- Enable first the rules that fit today's layer projects; rules that need module assemblies switch on per module when it moves.
- Fix existing violations, or list each as a narrow suppression with rule, reason, owner and review date.
- Document the checks in `docs/devops.md` and section 08 of the architecture.

## Capabilities

### New Capabilities

None. No behaviour spec applies; this is build and test tooling.

### Modified Capabilities

None.

## Impact

New projects under `src/backend` and `tests/backend`, a shared analyzer attachment for all backend projects, `DomusMind.slnx`, CI, `docs/devops.md` and `docs/architecture/08-crosscutting-concepts`. Some existing code may need rework or suppression. ADR-0024 wins where the issue text differs.
