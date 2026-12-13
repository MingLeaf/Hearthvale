# Project Reopen

## Current Static Baseline

| Check | Actual | Status |
| --- | --- | --- |
| Unity version | `2022.3.62f3c1 (1623fc0bbb97)` | Static baseline confirmed |
| Formal scene GUID | `48d50c9e36743b5478872439d8aacf31` | Static baseline confirmed |
| Build Settings | One enabled entry: `Assets/_Project/Scenes/Village.unity` | Static baseline confirmed |
| URP | `14.0.12` | Package manifest confirmed |
| Input System | `1.14.2` | Package manifest confirmed |
| Formal scene data | `Assets/_Project/Scenes/Village.unity` exists | Static baseline confirmed |
| Author FBX | GUID `8e590819e6512cd4687400d3587d8f0e` | Prior migration/reference evidence confirmed |
| Author Demo Scene | GUID `a6c782db10356fe4a93dd4985d7c143a` | Prior Demo-open/reference evidence confirmed |
| Restricted root | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/` is ignored | `.gitignore:85` confirmed |
| Staging | No staged files at audit time | Confirmed by empty `git diff --cached --name-only` |

## Unity Reopen Check - User Confirmed PASS

The user completed the Unity reopen check and accepted the following final state:

- Close and reopen the Unity project with version `2022.3.62f3c1`.
- Open `Assets/_Project/Scenes/Village.unity`.
- Confirm the sole formal scene root is `Village`, and the author source is the single `Village/AuthorLayout/Visual/FullScene` instance.
- Confirm `Camera/VillageCamera`, `Lighting`, `WorldRuntime/DayNightCycle`, `DebugCanvas`, `EventSystem` and both NightSockets have no missing references.
- Confirm Console has no compile error, missing script, missing asset, URP shader failure or second world-runtime error.
- Open `Edit > Project Settings > Editor Build Settings` and verify the single formal scene is first and enabled.

## Final Result

- Reopened with Unity `2022.3.62f3c1`.
- Formal Village loaded with its path and GUID intact.
- Build Settings retained the single enabled formal Village entry.
- Console showed no blocking compile error, missing script, missing asset, URP shader failure or duplicate Runtime error.
- Full EditMode and PlayMode suites were then executed successfully: 98 passed / 26 ignored and 7 passed respectively.
