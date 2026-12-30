# player-controller Specification

## Purpose

定义一个可操作且可回归验证的 Hearthvale 居民角色，使其能够使用项目自有输入在正式 Village 中以真实碰撞、动画和明确生命周期移动，同时不越过 World Runtime、摄像机或 NPC 的既有边界。

## Requirements

### Requirement: Player character is an approved and grounded resident

Village SHALL contain exactly one active project-owned player character using an approved medieval resident source, and the character MUST be visibly grounded, correctly oriented, proportionate to the formal village, and rendered with supported URP materials. The player SHALL be a player entity rather than an NPC, agent, or LLM-controlled actor.

#### Scenario: Approved character appears in the formal village

- **WHEN** the formal Village enters Play Mode
- **THEN** one resident model is visible at the configured spawn, its feet do not penetrate or visibly float above the supporting surface, its forward direction matches movement orientation, and no material renders as a missing-shader pink surface

#### Scenario: Root and visual transforms have separate responsibilities
- **WHEN** the Player Prefab is inspected
- **THEN** the Player root remains at unit scale, the CharacterController and movement values remain in world meters, and model scale, facing correction, and foot offset are confined to the Visual subtree

#### Scenario: Footing is checked through locomotion states
- **WHEN** Idle, Walk, and Run are inspected at rest and in actual movement
- **THEN** the character's feet remain acceptably aligned with the supporting surface without gross floating or penetration, and any residual offset is documented and consistent across states
#### Scenario: Character source is unavailable or unsuitable

- **WHEN** the approved character file, license evidence, required animation clips, or URP compatibility cannot be established
- **THEN** implementation and acceptance stop with the missing or incompatible item reported; an unapproved placeholder, paid asset, or complex generated model is not silently substituted

### Requirement: Gameplay input provides movement and sprint

The player SHALL use the project's Input System backend with a project-owned gameplay action map containing `Move` and `Sprint`. `Move` SHALL accept WASD as a two-dimensional input and `Sprint` SHALL accept Left Shift as a button. Legacy Input Manager APIs MUST NOT be used.

#### Scenario: Keyboard movement and sprint respond

- **WHEN** the player holds W, A, S, or D and optionally Left Shift in Play Mode
- **THEN** the character responds in the corresponding camera-relative horizontal direction and reaches walk or sprint locomotion respectively

#### Scenario: Legacy input is absent

- **WHEN** player input code and input configuration are inspected
- **THEN** movement and sprint are provided only through the configured Input System actions and no legacy `Input.GetAxis`, `Input.GetKey`, or equivalent Input Manager path is present

### Requirement: Player control authority can be disabled and restored safely

Player input and active horizontal movement SHALL be disabled through an explicit control-authority boundary. Disabling control MUST deactivate the gameplay action map, clear cached move and sprint values, reject stale input, and bring active horizontal movement to rest; restoring control MUST require a fresh enabled command and MUST NOT replay input captured while disabled.

#### Scenario: Movement input is cleared while control is disabled

- **WHEN** W and Left Shift are held, control is disabled, and the keys remain held
- **THEN** cached movement and sprint intent are cleared, active horizontal movement stops, and no movement is applied by a previously queued action

#### Scenario: Control is restored

- **WHEN** control is re-enabled after being disabled
- **THEN** the gameplay map becomes active again without duplicate callbacks, and current physical input starts a new movement intent without a stale sprint or direction state

#### Scenario: Held movement keys become a fresh intent after restore
- **WHEN** control is disabled while W and Left Shift remain held, then control is re-enabled without releasing either key
- **THEN** no stale cached intent is replayed; the next input update derives a fresh held-key movement and sprint intent, and action callbacks/subscriptions remain single-instance

### Requirement: Camera-relative movement is normalized and bounded

Horizontal movement SHALL be derived from the active main camera's planar forward and right directions. The two-dimensional input MUST be magnitude-clamped before direction resolution, and diagonal keyboard input MUST NOT produce a horizontal speed greater than the configured maximum for the active gait. A degenerate camera projection MUST fail safely without producing non-finite movement.

#### Scenario: Diagonal keyboard input does not increase speed

- **WHEN** W and D are held together while the camera orientation is valid
- **THEN** the resulting horizontal direction has unit maximum magnitude and measured speed does not exceed the same configured speed produced by a single direction

#### Scenario: Horizontal camera basis is stable within a frame
- **WHEN** movement direction, facing, and speed are resolved for one update
- **THEN** they use one consistent planar forward/right basis derived from the active camera, with no orientation jitter or inconsistent mixed-frame axes
#### Scenario: Camera-relative direction follows the active camera yaw

- **WHEN** the same Move input is evaluated with two different valid horizontal camera orientations
- **THEN** the resulting world movement directions rotate consistently with those camera orientations while preserving input magnitude and retaining no unintended vertical component

#### Scenario: Camera projection is degenerate

- **WHEN** the camera forward direction has no usable horizontal component
- **THEN** the controller rejects or safely resolves the frame without NaN, infinity, teleportation, or uncontrolled movement

### Requirement: Walk and sprint use calibrated acceleration and turning

The player SHALL distinguish walk and sprint through configured target speeds, acceleration, deceleration, and smooth facing rotation. Final production values MUST be calibrated from the imported character's actual dimensions and observed Village traversal, and the approved values MUST be recorded in verification evidence rather than inferred from unverified defaults.

#### Scenario: Walk and sprint reach distinct stable speeds

- **WHEN** the player moves forward without Sprint and then with Sprint on unobstructed ground
- **THEN** measured steady horizontal speed reaches the separately configured walk and sprint values, and neither gait exceeds its approved maximum

#### Scenario: Direction changes are smooth and speed remains bounded

- **WHEN** Move input changes direction without leaving the current gait
- **THEN** the character turns smoothly toward the new direction, diagonal input does not spike speed, and temporary overshoot remains within the configured movement contract

#### Scenario: Obstruction reduces actual movement

- **WHEN** the player holds movement input against a building, tree, crate, bench, cliff, water blocker, or SafetyBoundary
- **THEN** the CharacterController is prevented from crossing the blocker and actual horizontal displacement falls as expected without the controller bypassing collision through direct Transform movement

### Requirement: CharacterController provides gravity, grounding, and collision-aware traversal

The player SHALL use a CharacterController-based motor configured for the final character scale and formal collision proxies. Gravity and downward grounding SHALL keep the character on walkable surfaces; enabled step, slope, skin, radius, height, and center settings MUST be verified against actual roads, bridges, stairs, slopes, and terrain seams.

#### Scenario: Player settles on a valid spawn surface

- **WHEN** the player initializes from PlayerSpawn above a walkable ground or path
- **THEN** the character resolves to the supporting surface without falling through, spawning inside geometry, or remaining visibly suspended

#### Scenario: Gravity returns the player to ground

- **WHEN** the player begins slightly above a walkable surface with no upward action
- **THEN** gravity moves the character downward and grounded state becomes stable without repeated vertical jitter or accumulated fall speed

#### Scenario: Slopes, steps, bridges, and seams remain traversable

- **WHEN** the player walks across the approved roads, both bridges, and representative steps or slopes with their measured clearances
- **THEN** the CharacterController remains on the traversable surface, crosses continuous transitions without an unintended fall or blocking seam, and does not climb beyond the configured slope or step limits

### Requirement: Locomotion animation follows actual movement

The player SHALL animate Idle, Walk, and Run from actual horizontal movement rather than input intent alone. Animation SHALL blend between states smoothly, use looping locomotion clips, and MUST NOT apply root motion that competes with CharacterController authority.

#### Scenario: Idle, Walk, and Run correspond to movement

- **WHEN** the player is stationary, walking, and sprinting on unobstructed ground
- **THEN** the visible animation reads as Idle, Walk, and Run respectively and transitions do not visibly snap between clips

#### Scenario: Blocked movement does not continue showing full sprint

- **WHEN** the player holds Sprint and movement against an immovable obstacle that prevents sustained displacement
- **THEN** the animation response decreases according to actual measured movement instead of continuing a full-speed run cycle indefinitely

#### Scenario: Initialization and reset do not create an animation speed spike
- **WHEN** the player initializes, respawns at PlayerSpawn, or a scene reload creates a new player
- **THEN** Animator Speed starts from zero or the current actual displacement sample and never briefly plays full-speed Run from stale state

#### Scenario: Locomotion clips are looped and visually continuous
- **WHEN** Idle, Walk, and Run play beyond their source clip duration during actual movement
- **THEN** the approved clips loop without a discontinuity, excessive foot slide, or visible transition snap, and Apply records the observed loop/seam and gait calibration result
#### Scenario: Root motion cannot override controller displacement

- **WHEN** locomotion clips play and the player moves
- **THEN** world position changes are owned by the CharacterController path and animation root motion does not add independent translation

### Requirement: Player lifecycle is bound to PlayerSpawn and scene reload

The player SHALL initialize at `Village/Spawn/PlayerSpawn` using its position and facing, and the formal Village MUST retain exactly one player instance after load or reload. Input callbacks, Animator references, camera target references, temporary objects, and control state MUST be released on disable or scene unload and recreated without duplication.

#### Scenario: Scene load initializes the configured spawn

- **WHEN** the formal Village is loaded in Play Mode
- **THEN** exactly one player exists at PlayerSpawn, with its initialized facing derived from the spawn orientation and no duplicate player or competing main camera

#### Scenario: Scene reload cleans prior player state

- **WHEN** Village is unloaded and loaded again
- **THEN** the prior player's input callbacks and references no longer act on the new scene, and the reloaded scene contains one usable player with no stale input, duplicate Animator state, or duplicate camera target

#### Scenario: Player object is disabled during a future mode transition

- **WHEN** control authority is disabled while the player entity remains present
- **THEN** active horizontal movement and gameplay input stop while the existing entity can be retained for later control restoration

### Requirement: Player simulation follows authoritative WorldClock

The player SHALL consume the single simulation delta produced by the authoritative WorldClock advance, without creating a second player clock or independently recombining real delta and scale. Pause MUST freeze player horizontal movement, turning, gravity, collision advancement and Animator playback. Scale MUST proportionally change those player behaviors. Debug UI interaction SHALL NOT create gameplay movement input.

#### Scenario: Simulation pause freezes player behavior

- **WHEN** authoritative simulation is paused while the player holds a movement key
- **THEN** world time stops advancing and player horizontal position, turning, gravity and Animator playback remain frozen until simulation resumes

#### Scenario: Simulation scale drives player behavior

- **WHEN** authoritative simulation scale changes among `1x`, `2x`, `4x`, and `10x`
- **THEN** actual player displacement and animation playback rate increase proportionally to the selected scale while the configured walk/sprint design speeds remain `2.1/4.8 m/s`

#### Scenario: Player consumes the authoritative simulation delta
- **WHEN** WorldClock advances by a real-time delta
- **THEN** the runtime exposes the resulting game simulation delta once, and the player consumes that value rather than deriving an independent scaled delta from the real frame time
#### Scenario: Calendar compression does not multiply locomotion
- **WHEN** 1x 下日历每真实秒推进 60 秒，玩家在无遮挡地面匀速行走或跑步
- **THEN** 每真实秒产生 1 个实体模拟秒，实测速度分别为 2.1 和 4.8 m/s，允许 0.08 m/s 测量误差

#### Scenario: Debug UI commands remain separate from gameplay input

- **WHEN** a user clicks Pause, Resume, a time scale, or a visual preview control
- **THEN** no Move or Sprint intent is injected by those UI controls, and no second player clock is created

### Requirement: Real traversal acceptance validates the formal village

Player acceptance SHALL use an actual running player in the formal Village. It MUST verify normal ground and paths, continuous traversal of both bridges, blocking by buildings and large obstacles, blocking by trees, crates, and benches, blocking by water, cliffs, and SafetyBoundary, and practical approach to all functional areas and 17 anchors. Static validation, screenshots, or unit tests alone MUST NOT be reported as actual locomotion acceptance.

#### Scenario: Core route traversal is performed

- **WHEN** a tester operating the real player follows the approved traversal script through ground, roads, both directions across both bridges, and all six functional areas
- **THEN** the player reaches the intended usable approaches without falling through, leaving the map, entering blocked water or cliffs, or becoming permanently trapped, and the run records the route, result, and observed collision defects

#### Scenario: Blockers are exercised from the player side

- **WHEN** the player attempts representative approaches against buildings, trees, crates, benches, water, cliffs, and SafetyBoundary
- **THEN** each blocker prevents unintended passage while leaving the intended adjacent approach or bypass usable, with any failed or ambiguous case recorded rather than hidden by a passing summary

#### Scenario: A newly exposed collision defect is found

- **WHEN** actual movement exposes a gap, poor seam, floating proxy, or incorrect blocker that was not detected by prior static validation
- **THEN** the failure is reported and only a bounded local collision repair may be proposed or applied; the formal village is not rebuilt or re-authored on a large scale

#### Scenario: Verification evidence is reproducible

- **WHEN** the player result is reviewed
- **THEN** it identifies the Unity baseline, formal scene and spawn, actual input script, measurements or observations, automated suite results, and representative runtime evidence, and Statics or screenshots are not mislabeled as actual movement acceptance

### Requirement: Automated verification preserves existing regression coverage

Apply SHALL audit the previous baseline's ignored tests and ignored reasons before adding player tests. The Change MUST NOT delete valid tests, add unjustified Ignore attributes, weaken existing assertions, or omit applicable World Runtime, Village, UI, third-party, and engineering regression suites.

#### Scenario: Existing ignored tests are accounted for

- **WHEN** automated verification begins
- **THEN** the previous EditMode ignored tests are enumerated with names and reasons, unchanged valid tests remain present, and any new skip has an evidence-backed reason

#### Scenario: Full regression suites remain applicable

- **WHEN** player controller implementation is complete
- **THEN** full EditMode and PlayMode suites execute against the formal scene baseline in addition to the new player tests, and failures are reported rather than hidden by filters or assertion removal

### Requirement: Player control authority can delegate to bounded automatic approach

玩家自动接近 MUST 仍由 `PlayerController`/`PlayerMotor` 唯一驱动 `CharacterController`，复用既有子步、重力、碰撞与动画契约。接近期间玩家主动移动或冲刺输入 MUST 立即取消接近并恢复输入权威；`SetControlEnabled(false)`（含切换观察模式）MUST 取消接近；接近 MUST NOT 直接写 Transform、传送或吸附玩家；接近的位移与超时 MUST 遵守 WorldClock 暂停与倍率；接近到达、失败或取消后玩家 MUST 立即回到正常输入控制。

#### Scenario: Approach moves only through CharacterController under WorldClock time

- **WHEN** 自动接近在 `1x` 或 `4x` 下运行且世界未暂停
- **THEN** 玩家只经 `CharacterController.Move` 沿路径位移，动画速度来自实际位移；暂停时位移冻结，恢复后从原位置继续，不建立第二时钟

#### Scenario: Manual movement input cancels approach and restores input authority

- **WHEN** 自动接近进行中玩家按下移动键或冲刺
- **THEN** 接近立即取消，玩家不瞬移，随后按玩家输入移动，且不提交被取消的对话请求

#### Scenario: Disabling player control cancels approach

- **WHEN** 自动接近进行中 `SetControlEnabled(false)` 被调用（包括请求切换观察模式）
- **THEN** 接近立即取消，玩家水平速度清零并保持原地，恢复控制后不自动续接近

#### Scenario: Approach never teleports or writes Transform directly

- **WHEN** 自动接近开始、行进、重算或结束
- **THEN** 玩家位置变化只来自 `CharacterController` 位移，不存在直接设置 Transform 位置、吸附 NavMesh 或传送

### Requirement: Text input focus suppresses gameplay input

当已批准的文本输入控件（TMP InputField）获得焦点时，玩家 Gameplay 输入（Move/Sprint）MUST 被抑制且 MUST NOT 驱动角色移动；失去焦点后 MUST 以当前设备状态重新建立意图，不重放旧输入。该抑制 MUST 与观察相机既有的文本焦点抑制一致，并覆盖手动输入取消接近的判定。

#### Scenario: Typing in the dialogue input does not move the player

- **WHEN** 居民模式下玩家选中对话输入框并键入包含 WASD 的文字或按下 Left Shift
- **THEN** 玩家角色不移动、不冲刺，接近不被误判为手动移动输入

#### Scenario: Leaving the input field restores fresh input

- **WHEN** 玩家从输入框取消焦点后按下移动键
- **THEN** Gameplay 输入以当前设备状态重新生效，玩家按新输入移动，不重放聚焦期间的按键
