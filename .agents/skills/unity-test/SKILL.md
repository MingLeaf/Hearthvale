---
name: unity-test
description: Use to add, run, and diagnose Unity EditMode or PlayMode tests and produce structured test evidence.
metadata:
  short-description: Run Unity automated tests
---

# Unity Test

## Trigger

Use for new tests, failing tests, test infrastructure, or acceptance runs.

## Test Placement

- Pure rules, parsers, math, and state machines: EditMode tests.
- MonoBehaviour lifecycle, scene loading, input, physics, animation, rendering, persistence integration: PlayMode tests.
- Current project test roots are under Assets/_Project/Tests.

## Workflow

1. Add the smallest regression test that fails for the right reason.
2. Run the targeted test first when possible.
3. Run the full EditMode suite.
4. Run the full PlayMode suite for scene or runtime integration.
5. Read the XML result and Unity log together.
6. Distinguish failed, skipped, inconclusive, and not-run tests.
7. Fix product code, not test expectations, unless the expectation contradicts the approved spec.
8. Record totals, pass/fail/skip, duration, result paths, and residual limitations.

## Interactive Editor

Use the MCP test resource or test tool while the Editor is open. Read an effective test catalog before assuming a tool name or parameter.

## Batch Mode

Close Unity Editor, then use:

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode

Results are written under .ai-tools/test-results.

## Guardrails

- Do not skip, mute, or delete failing tests to finish a task.
- Do not treat a zero process exit code as proof without checking the result XML.
- Do not share one Unity Library across parallel worktrees.
- Do not patch third-party package tests.

## Acceptance

- Target regression is covered.
- Relevant suites pass or failures are honestly reported.
- Result artifacts and command paths are recorded.
