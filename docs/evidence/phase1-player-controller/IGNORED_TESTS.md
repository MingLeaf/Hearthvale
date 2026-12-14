# Ignored Test Audit

- Date: 2026-12-13 (Asia/Shanghai)
- Baseline: previous Change EditMode had 26 ignored tests.
- Current full EditMode: 26 ignored, unchanged count; no `Ignore` attribute was added, removed or edited by `phase1-player-controller`.
- Explicit evidence capture: `Hearthvale.Tests.PlayMode.PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames` is marked `[Explicit]` because it requires a graphics device and writes 33 evidence frames. It is not part of the default PlayMode acceptance suite.

| # | Test | Recorded reason |
| ---: | --- | --- |
| 1 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(Trigger)` | OneTimeSetUp: Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch. |
| 2 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(WrongSize)` | OneTimeSetUp: Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch. |
| 3 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(ExtraComponent)` | OneTimeSetUp: Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch. |
| 4 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(UnknownChild)` | OneTimeSetUp: Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch. |
| 5 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation(DuplicateSegment)` | OneTimeSetUp: Legacy safety-boundary preflight applies only to archived old-map fixtures; replacement safety is validated by the collision branch. |
| 6 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.ThirdEnabledDirectionalLightAbortsPreflightWithoutPartialMutation` | Legacy preflight applies only to archived old-map fixtures; replacement scenes are refused by the fail-closed guard. |
| 7 | `Hearthvale.Tests.EditMode.VillageArtToolingTests.UnknownObjectInsideOwnedArtRootAbortsPreflightWithoutPartialMutation` | Legacy preflight applies only to archived old-map fixtures; replacement scenes are refused by the fail-closed guard. |
| 8 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.ApprovedCustomTypeAtWrongPathAndUnknownHearthvaleBehaviourAreRejectedPrecisely` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 9 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.ApprovedLocalLightWithWrongTypeFailsWithSpecificPath(Directional)` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 10 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.ApprovedLocalLightWithWrongTypeFailsWithSpecificPath(Spot)` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 11 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.ApprovedLocalLightWithWrongTypeFailsWithSpecificPath(Rectangle)` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 12 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.CameraMonoBehaviourFailsValidatorAndPolicy` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 13 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.DisabledNightFillFails` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 14 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.DynamicLightingAndAmbientParametersRemainValidWhenStructureIsPreserved` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 15 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.DynamicLocalLightParametersRemainValidWhenStructureIsPreserved` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 16 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.ExtraSpotAndRectangleLightsFailWithSpecificPaths` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 17 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.MissingApprovedLocalLightFailsWithSpecificPath("Village/Lighting/NightLights/Bonfire Light")` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 18 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.MissingApprovedLocalLightFailsWithSpecificPath("Village/Lighting/NightLights/Lantern Light")` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 19 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.MissingDirectionalLightFailsWithSpecificDiagnostics` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 20 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.MissingNightFillFailsWithSpecificDiagnostics` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 21 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.NightFillWithShadowsFails` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 22 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.NightFillWithWrongTypeFails(Point)` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 23 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.NightFillWithWrongTypeFails(Spot)` | OneTimeSetUp: Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 24 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.SecondEnabledDirectionalLightFails` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 25 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.TemporaryFormalScenePassesValidatorBeforeMutation` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
| 26 | `Hearthvale.Tests.EditMode.VillageArtValidatorRuntimePolicyTests.UnapprovedPointLightFailsWithSpecificPath` | Legacy old-map structural validator assertions are superseded for the replacement scene. |
