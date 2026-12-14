---
name: unity-review
description: Use to review a Unity diff for spec compliance, architecture, correctness, asset safety, test quality, security, and regressions.
metadata:
  short-description: Review Unity changes rigorously
---

# Unity Review

## Trigger

Use before accepting a Unity feature, refactor, scene change, package change, or substantial bug fix.

## Review Order

1. Spec and approval: compare the diff with the active OpenSpec Change and affected formal specs.
2. User work preservation: identify unrelated pre-existing modifications.
3. Architecture: enforce Presentation, Gameplay, Agent Runtime, Cognition, and Infrastructure dependency direction.
4. Authority: confirm LLM output cannot directly mutate world state and actions are validated.
5. Async safety: inspect main-thread blocking, cancellation, timeout, stale results, and exception paths.
6. Unity assets: inspect .meta, GUID, prefab, scene, package, and ProjectSettings impact.
7. Tests: check deterministic coverage, edge cases, PlayMode integration, and whether tests assert behavior rather than implementation trivia.
8. Security: search for secrets, sensitive logs, runtime databases, saves, and private memory leakage.
9. Performance: identify obvious per-frame allocations, LLM loops, SQLite loops, or unbounded work.
10. Evidence: require actual command output, screenshots, logs, and known limitations.

## Findings Format

- Severity: blocker, high, medium, low.
- File and line.
- Concrete failure mode.
- Why project rules or specs require a change.
- Smallest safe remediation.

## Reject

- Unapproved gameplay or scene changes.
- Placeholder or fake implementations.
- Hidden exceptions or disabled tests.
- Private cognition exposed through public UI or caches.
- Broken .meta or prefab links.
- Claims without executed verification.

## Acceptance

- Blockers are resolved or explicitly reported.
- Reviewed diff has no unexplained scope expansion.
- Verification evidence matches the claimed result.
