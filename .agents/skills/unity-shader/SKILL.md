---
name: unity-shader
description: Use for URP 14 shader, Shader Graph, material, lighting, post-processing, or rendering work in Hearthvale.
metadata:
  short-description: Develop URP shaders and rendering
---

# Unity Shader

## Trigger

Use for URP shaders, Shader Graph, materials, renderer features, lighting, post-processing, or rendering compatibility.

## Baseline

- Unity 2022.3.62f3c1.
- URP 14.0.12.
- Do not silently migrate to another render pipeline or Unity version.
- Do not edit third-party shaders or post-processing source without explicit approval.

## Workflow

1. Identify the target renderer and URP asset.
2. Reproduce the visual issue with current materials and lighting.
3. Choose the simplest supported approach: existing URP shader, material property, Shader Graph, then handwritten shader only if necessary.
4. Preserve batching and render queue expectations.
5. Wait for shader compilation and read Console for errors.
6. Validate in the formal scene under day/night lighting when relevant.
7. Capture before and after screenshots from the approved Game View.
8. Check performance impact with Frame Debugger or Profiler when the change is non-trivial.

## Common Failures

- Pink materials usually indicate an unsupported shader or missing import.
- Shader Graph changes may need reimport of dependent materials.
- Transparent surfaces require sorting and depth considerations.
- URP camera stacking and post-processing require explicit camera ownership.
- Built-in Standard materials are not acceptable for new project-owned renderers.

## Acceptance

- Shader compiles without errors.
- Material references resolve.
- Target visual behavior is visible in Play Mode.
- No unacceptable performance or sorting regression is observed.
- Evidence and limitations are recorded.
