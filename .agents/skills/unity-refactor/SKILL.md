---
name: unity-refactor
description: Use for behavior-preserving Unity code or asset restructuring with explicit baseline and regression verification.
metadata:
  short-description: Refactor Unity code safely
---

# Unity Refactor

## Trigger

Use for behavior-preserving code cleanup, module extraction, dependency inversion, naming, assembly boundaries, or testability improvements.

## Preconditions

- Establish the baseline tests and Git diff.
- Refactor only one coherent responsibility at a time.
- Do not mix gameplay changes, visual redesign, package upgrades, and broad formatting.
- Do not introduce an assembly definition until the module boundary is stable and approved.

## Workflow

1. Record current public contracts and failing/passing tests.
2. Add characterization tests where coverage is weak.
3. Move pure logic out of Unity lifecycle code where feasible.
4. Preserve serialized field names or perform an approved migration with evidence.
5. Compile and run the smallest relevant suite after each structural step.
6. Run the full relevant suite and Play Mode smoke at the end.
7. Review the diff for unrelated asset churn or accidental .meta changes.

## Project Rules

- Gameplay and Cognition must not depend upward on UI or scenes.
- LLM output remains a proposal, never authoritative state.
- Async lifecycles require cancellation and stale-result protection.
- Do not create speculative abstractions or empty modules.

## Acceptance

- Behavior and serialized references are preserved.
- Tests pass before and after.
- Dependency direction is clearer, not merely moved.
- No unrelated feature or scene behavior changed.
