# World Runtime Carryover Supplemental Acceptance

- Date: 2026-12-15 Asia/Shanghai.
- Historical archive: `openspec/changes/archive/2026-12-09-phase1-world-runtime/`.
- Historical archive was not modified. Tasks 10.5, 10.6 and 11.8 remain historically unchecked; this file records the later supplemental evidence without backfilling history.

## User acceptance record

- During Camera Apply manual acceptance, the user manually exercised the current Windows build UI and was asked to check Resident mode, Observer mode, time controls (`00:00`, `06:00`, `12:00`, `18:00`, `Exit Preview`), NightFill, bonfire, lantern and restored authoritative lighting.
- User feedback on 2026-12-15: `观察模式有问题，其余pass`.
- After the Observer wheel zoom fix, user feedback on 2026-12-15: `验收通过`.

## Coverage mapping

### 10.5 — Final Game View screenshots

Covered by the final lighting implementation captures under `docs/evidence/phase1-camera-system/world-runtime-carryover/`:

- `01-authoritative-baseline.png`
- `02-paused.png`
- `03-time-scale-10x.png`
- `04-preview-midnight.png`
- `05-preview-dawn.png`
- `06-preview-noon.png`
- `07-preview-dusk.png`
- `08-authoritative-restored.png`

The labels distinguish authoritative time, paused/scale state and `PREVIEW` time. These are actual Unity Game View captures, not composited images.

### 10.6 — Real UI interaction and midnight continuity

- `WorldRuntimeCarryoverEvidenceCapture` invokes the real `Button.onClick` path for Pause/Resume, 2x/4x/10x, the four preview buttons and Exit Preview while capturing Editor PlayMode evidence.
- User manual acceptance included the current Windows build time and preview controls and explicitly returned `其余pass`.
- `WorldTimeRuntimeTests.MidnightAdvancePublishesFourMinutesOneHourAndOneDayInOrder` and the lighting tests cover the 23:59-to-00:00 boundary ordering and continuous visual sample behavior.
- Console/Player log contained no blocking exception during the recorded runs.

### 11.8 — Final nighttime visual check

- Final midnight, dawn, noon, dusk and restored-authoritative captures are listed above.
- The user reviewed the final time/preview UI and lighting presentation and recorded `其余pass`; final Camera acceptance was then recorded as `验收通过`.
- Old all-black captures remain only historical pre-fix evidence and are not acceptance evidence.

## Boundary

This supplemental record covers the carryover without altering the archived World Runtime Change, its task states, or its 2026-12-09 acceptance dates.