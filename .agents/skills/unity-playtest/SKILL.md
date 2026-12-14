---
name: unity-playtest
description: Use to run the Unity game, exercise approved interactions, inspect runtime state, and capture visual evidence.
metadata:
  short-description: Run and verify gameplay
---

# Unity Playtest

## Trigger

Use for any interaction, scene, camera, player, UI, animation, AI behavior, persistence, or build acceptance that needs observed runtime behavior.

## Preconditions

- Open the project with Unity 2022.3.62f3c1.
- Wait for asset import and compilation.
- Confirm the intended scene is active and save unrelated user changes before Play Mode only with authorization.

## Workflow

1. Read mcpforunity://editor/state and the active scene.
2. Read Console errors before starting to establish the baseline.
3. Check the scene hierarchy and required components.
4. Enter Play Mode through manage_editor action play.
5. Wait for initialization and read Console again.
6. Exercise the approved interaction using project input, test hooks, or a deterministic PlayMode test driver.
7. Query runtime state through an approved debug component, MCP resource, or test hook. Do not infer behavior only from source code.
8. Capture a screenshot with manage_camera action screenshot. Prefer a stable file under docs/evidence or .ai-tools/logs during exploration.
9. Stop Play Mode through manage_editor action stop, even after a failure.
10. Preserve structured evidence: command, scene, time, result, screenshot, log excerpt, and any limitation.

## Hearthvale Checks

- Village is the formal scene; Build Settings must keep it enabled and first.
- Player, camera, World Runtime, EventSystem, and runtime debug UI have single ownership.
- WorldClock pause and speed affect player behavior according to the approved player Change.
- NPC or LLM claims are never treated as authoritative world state.
- Persistence work must include save, exit, reload, and cognition recovery.

## Interaction Rules

- Prefer deterministic test hooks over blind coordinate clicking.
- Do not change timeScale globally as a shortcut for WorldClock behavior.
- Do not leave temporary objects, scenes, screenshots, or Play Mode running without cleanup and reporting.
- If visual confirmation is impossible, report the exact blocker.

## Acceptance

- Runtime entry and exit succeed.
- Approved behavior is observed, not merely inferred.
- Relevant Console errors and warnings are reviewed.
- Screenshot or structured runtime evidence exists when applicable.
- Temporary verification objects are removed.
