# Approval Record

- Date: 2026-12-13 (Asia/Shanghai)
- Change: `phase1-player-controller`
- Approved by: user
- Approved scope: current Proposal, Design, `player-controller` Spec Delta, `village-greybox` Spec Delta, and the tracked 54-task Apply plan.
- Explicit approvals: `Worker_Male` with Generic Avatar and project-owned URP Lit materials; WorldClock pause/scale independence from player frame movement; temporary fixed-offset VillageCamera follow; 54-task scope.
- Follow-up approval (2026-12-14): use camera raycasts to fade mapped scene occluders above/around the player; 3-task occlusion amendment; user accepted the completed status for closure preparation.
- Follow-up correction approval (2026-12-14): fix tree-canopy-only occlusion and expand all four map mountain boundaries; user corrected the scope and instructed implementation with “动手”; user then manually adjusted all four boundaries and reported acceptance on 2026-12-14.
- Apply authorization: granted.
- Archive/Git authorization: not granted. `git add`, commit, push, and Archive remain prohibited.
## Time-contract supersession

- On 2026-12-13, after gameplay review, the user superseded the original player-independence approval: WorldClock pause and 2x/4x/10x must now drive player movement, gravity, turning, collision advancement and animation playback.
- The active Proposal/Design/Spec/Tasks were updated accordingly and OpenSpec strict validation passed.
