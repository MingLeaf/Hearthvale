---
name: unity-feature
description: Use for an approved OpenSpec Unity gameplay feature that requires code, scene configuration, tests, and runtime acceptance.
metadata:
  short-description: Complete Unity feature loop
---

# Unity Feature

## Trigger

Use for a gameplay feature after its OpenSpec Change is approved. Do not use for tooling-only maintenance unless the request explicitly says so.

## Required Order

1. Read AGENTS.md, docs/ROADMAP.md, the active OpenSpec Change, approved specs, and affected architecture docs.
2. Confirm the requested work is inside the approved Change. Report and stop on conflicts or missing approval.
3. Record the baseline: Git status, affected scenes/prefabs, package versions, and tests that currently pass.
4. Implement the smallest coherent slice. Keep authoritative game rules in pure C# where practical.
5. Configure Unity objects through Editor automation. Preserve existing scene objects, prefab instances, GUIDs, and .meta files.
6. Refresh Unity, wait for compilation, read Console errors, and fix them.
7. Add or update EditMode tests for deterministic rules and PlayMode tests for engine integration.
8. Enter Play Mode, exercise the real behavior, read runtime state and Console, capture a screenshot when relevant, then stop Play Mode.
9. Report verified results, unverified items, changed files, and the next action. Do not archive, commit, or push without explicit approval.

## Tool Priority

- Interactive Unity operations: unityMCP tools listed in ../_shared/references/unity-mcp.md.
- Console and compile state: read_console and mcpforunity://editor/state.
- Scene and hierarchy: manage_scene, find_gameobjects, manage_gameobject.
- Components, prefabs, and assets: manage_components, manage_prefabs, manage_asset.
- Test and build: the MCP test resource or scripts/ai/unity.ps1 when the Editor must be closed.
- File edits: normal repository tools only for project-owned files.

## Project Constraints

- Unity 2022.3.62f3c1 and URP 14.0.12 are fixed until an approved Change says otherwise.
- LLM output may not mutate authoritative world state.
- Core behavior must remain testable without MonoBehaviour lifecycle.
- Do not edit Assets/ThirdParty source files.
- Do not change scenes, prefabs, ProjectSettings, or package versions outside an approved scope.
- Do not add abstractions or directories for unknown future requirements.

## Failure Handling

- A compile error blocks runtime acceptance. Fix it; do not hide it.
- If Editor and MCP disagree, trust Unity Editor state and logs.
- Limit each repair hypothesis to three attempts; escalate a concrete blocker instead of looping.
- If UI or interaction cannot be observed, report it as unverified rather than calling it complete.

## Acceptance

- Compilation succeeds with no new errors.
- Relevant EditMode and PlayMode tests pass.
- The approved user-visible behavior is observed in Play Mode.
- Console has no new unhandled exception or missing-reference error caused by the change.
- Assets retain valid .meta files and GUID references.
