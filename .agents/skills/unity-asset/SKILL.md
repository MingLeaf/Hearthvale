---
name: unity-asset
description: Use for importing, moving, validating, or configuring Unity assets, textures, models, materials, and meta files.
metadata:
  short-description: Manage Unity assets safely
---

# Unity Asset

## Trigger

Use for asset import, texture/material/model configuration, asset moves, folder creation, or integrity checks.

## Guardrails

- Project-owned assets belong under Assets/_Project.
- Third-party assets belong under Assets/ThirdParty.
- Do not edit third-party source content without explicit approval.
- Do not delete or rewrite .meta files manually. Let Unity preserve them.
- Do not move assets with operating-system tools when Unity references may need reconnection.
- Keep licenses and provenance records current.

## Workflow

1. Identify the asset owner and all known references.
2. Check the OpenSpec scope and license/provenance requirements.
3. Import with the approved path and settings.
4. Use manage_asset or an approved importer for operations Unity should own.
5. Wait for import completion, then read Console and asset state.
6. Validate renderer shaders, material slots, texture import, scale, pivot, and model direction.
7. Run asset contract tests and open affected prefabs/scenes.
8. Run scripts/ai/check-repository.ps1 to detect missing .meta or obvious sensitive files.
9. Report asset hash when provenance matters.

## Import Settings

- URP 14.0.12 is the render pipeline.
- Use project-owned URP Lit materials for new renderers.
- Preserve animation clips and avatar configuration unless the Change specifies otherwise.
- Prefer Linear color space behavior consistent with the current project.
- Avoid importing whole sample packs when only selected files are approved.

## Acceptance

- Unity import completes without errors.
- References resolve and no pink materials appear.
- .meta files exist and remain stable.
- Tests pass and runtime appearance is checked when relevant.
- Licenses and provenance are recorded for downloaded assets.
