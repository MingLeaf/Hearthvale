---
name: unity-prefab
description: Use to create or maintain prefabs, nested instances, component references, variants, and prefab contracts.
metadata:
  short-description: Maintain Unity prefabs safely
---

# Unity Prefab

## Trigger

Use for creating, modifying, validating, or reviewing prefabs and nested prefab instances.

## Guardrails

- Preserve every Asset GUID unless an approved migration explicitly changes it.
- Do not rebuild a prefab from scratch when a targeted override is sufficient.
- Do not leave missing scripts, empty required references, or duplicated root components.
- Third-party prefabs are read-only unless the approval explicitly covers them.
- Keep runtime logic in project-owned prefabs under Assets/_Project/Prefabs.

## Workflow

1. Locate the prefab asset and all scene instances with find_gameobjects and manage_prefabs.
2. Read the component contract and affected tests.
3. Modify the prefab asset or instance with the smallest scoped change.
4. Refresh and compile.
5. Reopen or inspect the prefab through MCP to verify components, references, and transforms.
6. Run prefab contract tests and scene integrity tests.
7. Enter Play Mode when component lifecycle matters.
8. Verify no missing references or pink materials.
9. Report the prefab, nested assets, and GUIDs that were intentionally preserved.

## Hearthvale Examples

- Player.prefab owns Player root motion, CharacterController, input reader, animation driver, and visual hierarchy.
- Village prop prefabs are generated or imported project assets and must remain stable for scene references.

## Acceptance

- Prefab loads without errors.
- Expected components and references are present exactly once.
- Existing instances retain their links.
- Tests and runtime behavior pass.
- No unrelated prefab churn.
