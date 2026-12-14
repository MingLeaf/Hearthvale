---
name: unity-optimize
description: Use for profiling frame time, CPU, GC, rendering, memory, assets, or physics and for applying measured Unity optimizations.
metadata:
  short-description: Measure and optimize Unity
---

# Unity Optimize

## Trigger

Use for performance profiling, frame budget analysis, GC spikes, draw calls, overdraw, physics cost, asset memory, or measured optimization.

## Rule

No performance claim is valid without an actual Profiler, Memory Profiler, Frame Debugger, or build telemetry capture from this project.

## Workflow

1. Define the scenario, hardware, Unity version, build type, resolution, and target metric.
2. Capture a baseline with the same fixed scenario.
3. Identify the dominant cost before changing code or assets.
4. Apply one bounded optimization aligned with the approved Change.
5. Re-run the same capture and compare actual values.
6. Run functional tests and a Play Mode visual check to detect regressions.
7. Report measured data, capture paths, variance, and scenarios not tested.

## Hearthvale Focus

- Main-thread allocation and per-frame string formatting.
- Camera-relative player movement and animation update cost.
- Village renderer count, material batching, shadow distance, URP renderer features.
- Future NPC search, perception, memory retrieval, SQLite, and LLM scheduling should be frequency-layered and off-main-thread.
- LLM and database calls must never be placed in Update loops.

## Guardrails

- Do not trade correctness or authoritative state integrity for a micro-optimization.
- Do not optimize based only on source inspection.
- Do not introduce object pools or caches without a measured need and lifecycle owner.
- Keep Profiler captures and logs out of Git unless explicitly approved as evidence.

## Acceptance

- Baseline and after metrics exist.
- Scenario is reproducible.
- Functional behavior remains verified.
- Improvement or regression is reported honestly.
