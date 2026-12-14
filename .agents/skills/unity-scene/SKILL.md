---
name: unity-scene
description: Use for approved scene loading, hierarchy setup, object placement, lighting, camera, and scene validation.
metadata:
  short-description: Build and validate scenes
---

# Unity Scene

## Trigger

Use for approved scene creation, replacement, hierarchy changes, placements, cameras, lighting, or scene validation.

## Guardrails

- Read the active OpenSpec Change before touching a formal scene.
- Prefer MCP scene tools over raw YAML edits.
- Never open a new scene while the current scene has unsaved user changes without authorization.
- Preserve scene GUID, Build Settings order, .meta files, prefab references, and existing author layout.
- Do not delete or regenerate author objects as a shortcut for an installer bug.

## Workflow

1. Read docs/ROADMAP.md and the approved scene specification.
2. Capture the active scene path, hierarchy summary, and baseline hash.
3. Load or create only the approved scene.
4. Make changes through scripts or MCP and keep installers idempotent.
5. Refresh assets and compile.
6. Run scene validation and the related EditMode tests.
7. Inspect the hierarchy for duplicate roots, orphaned objects, missing references, and unexpected components.
8. Enter Play Mode for camera/lighting/interaction-sensitive scenes.
9. Capture screenshots from the approved Game View.
10. Save only the intended scene and report the diff.

## Hearthvale Scene Facts

- Formal scene: Assets/_Project/Scenes/Village.unity.
- Build Settings contains Village as the enabled entry scene.
- The approved runtime hierarchy includes WorldBootstrap, DayNightCycle, RuntimeDebugUI, Player, and a temporary camera adapter for the player Change.
- Later NPC, NavMesh, persistence, formal camera, or interaction systems require separate approved Changes.

## Common Failures

- Missing prefab: verify GUID and import.
- Scene marked dirty after opening: inspect script initialization and Editor changes.
- Lighting differences: compare Color Space, URP asset, exposure, and environment lighting.
- Duplicate camera or EventSystem: inspect runtime policy and installation logs.
- Missing reference: use the scene validator and identify the exact object.

## Acceptance

- Scene loads without errors.
- Required hierarchy and references are exact.
- Validator and tests pass.
- Runtime visual behavior is observed.
- Scene and asset diffs contain no unrelated churn.
