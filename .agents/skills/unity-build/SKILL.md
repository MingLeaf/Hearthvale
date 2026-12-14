---
name: unity-build
description: Use to produce or diagnose a Windows PC build, validate player startup, and record build evidence.
metadata:
  short-description: Build and validate Windows player
---

# Unity Build

## Trigger

Use for build setup, Windows player generation, build failure diagnosis, or release-candidate validation.

## Baseline

- Target: Windows 64-bit PC.
- Unity 2022.3.62f3c1.
- Build script: Assets/_Project/Editor/Automation/CommandLineBuild.cs.
- Default output: Builds/Windows/Hearthvale.exe.
- Build outputs are generated files and should not be committed without explicit approval.

## Workflow

1. Confirm the approved scene list and Build Settings order.
2. Close Unity Editor before a batch build against the same project.
3. Run:

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows

4. Check the build log and confirm the executable exists.
5. Launch the player, observe startup, scene load, input, and shutdown.
6. Capture the player log and a screenshot when relevant.
7. Read the build summary for errors, warnings, size, and duration.
8. Report path, size, hash, launch result, and unverified platforms.

## Failure Handling

- License failure: report as environment blocker.
- Missing Windows module: report the missing module; do not silently switch target.
- Compile failure: fix source and rerun.
- Missing scene or asset: restore the reference, do not add placeholder content.
- Pink or missing content: inspect shader/package import in the player log.

## Acceptance

- Build process and player startup are both verified.
- Build contains the approved scenes and no secrets.
- Runtime behavior is observed in the built player when the task requires release-quality proof.
