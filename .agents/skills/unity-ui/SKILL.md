---
name: unity-ui
description: Use for uGUI, TextMeshPro, HUD, dialogue, debug panels, layout, interaction, and visual acceptance in Hearthvale.
metadata:
  short-description: Build and verify Unity UI
---

# Unity UI

## Trigger

Use for Canvas, uGUI, TextMeshPro, HUD, dialogue, quest, debug, or interaction work.

## Current Scheme

- Hearthvale currently uses uGUI and TextMeshPro for runtime debug UI and presentation.
- Do not introduce UI Toolkit runtime UI or a second UI framework without an approved Change.
- Existing runtime debug UI is owned by Presentation and must not become a hidden gameplay API.

## Workflow

1. Identify the owning scene, canvas, prefab, and presentation assembly.
2. Check existing visual language, resolution, anchors, safe area, and input mapping.
3. Build with project-owned prefabs and components. Avoid duplicating existing panels.
4. Keep gameplay state outside UI scripts. UI reads authorized snapshots or events.
5. Verify the intended 16:9 and at least one constrained aspect ratio at 1920x1080.
6. Enter Play Mode and capture a screenshot after required state changes.
7. Check text clipping, overlap, scale, raycast blocking, focus, and input capture.
8. Test with mouse and keyboard where applicable.
9. Stop Play Mode and report visual evidence plus unresolved layout risks.

## Project Constraints

- UI copy is player-facing and must be concise.
- Private NPC cognition must not be exposed through a broad debug panel without explicit authorization.
- Do not hardcode secrets, model responses, or full private memory text.
- Avoid per-frame string allocation in update loops.
- Do not modify third-party fonts or shaders.

## Common Failures

- Blurry text: verify Canvas scale and TMP font asset import.
- No clicks: inspect EventSystem, GraphicRaycaster, and input module.
- UI blocks movement: check focus and action-map ownership.
- Incorrect scaling: inspect anchors and CanvasScaler before changing resolution.
- Pink image: verify URP-compatible material and texture import.

## Acceptance

- Layout is readable at target resolution.
- Interactions work and do not leak input to gameplay.
- Game state remains authoritative outside UI.
- Screenshots and any visual limitations are reported truthfully.
