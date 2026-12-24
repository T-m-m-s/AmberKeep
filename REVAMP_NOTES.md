# AmberKeep revamp notes

Read this first in a new session, then continue from the next approved phase.

## Status

| Phase | State |
|---|---|
| 0 Audit | Done and approved, branch `audit` |
| 0.5 Upgrade to Unity 6.7 LTS | Done on `upgrade-6.7` (6000.7.1f1). Restore point: tag `pre-upgrade` |
| 1 Foundations | In progress on `revamp`, created from `upgrade-6.7` |
| 2 to 4 | Not started |

## Decisions

- 2026-12-24: `com.unity.pipeline` 1.2.0 added and Unity CLI updated to 1.4.0, both approved by the user.
- 2026-12-24: `Assets/_LocalAssets` and the other git-ignored asset folders are leftovers of early test models (user, "99% sure"). The castle kit once lived there and is now in `Assets/Castle`; the audit found no castle asset missing.
- 2026-12-24: the project stays unlinked from Unity Cloud (`--no-cloud`). The user allowed accepting the Unity Editor Software Terms for 6000.7.1f1 if the editor asks.
- 2026-12-24: `com.unity.charactercontroller` removed (user left the choice to Claude). It is the DOTS package; nothing used it. The player uses the built-in `CharacterController`.
- 2026-12-24: the user allowed going on to later phases without waiting for an OK while away. Not covered: pushing, new packages, downloads, deletions. Game feel still needs a playtest.
- `upgrade-6.7` must branch from `audit`, so the agents, capture scripts and these notes carry forward.

## Working setup

- Agents: `.claude/agents/builder.md` (claude-sonnet-5-6) and `reviewer.md` (claude-opus-5-6, no edit tools). New agent files can take a few minutes or a new session to load.
- Set `UNITY_NO_AUTH_BROKER=1` and `UNITY_PROJECT_PATH` for every Unity CLI call. Without the first, CLI 1.4.0 asks for the system password.
- Before Play mode: `unity command editor set_auto_tick`. Prove that `Time.frameCount` advances. Never clear the console.
- Play mode writes the real PlayerPrefs in `~/.config/unity3d/DefaultCompany/EP2526/prefs`. Back it up first.
- A level opened directly has no `CollectiblesInventory` (it exists only in Main Menu). Pickups fail there, and resting at a bonfire deletes the saved collectibles key.
- `AgentScripts/CaptureViews.cs` renders the fixed "before" views again; its header lists the steps. The images are in `Screenshots/before/` (55 MB), kept only on this machine: `.git/info/exclude` ignores the folder.
- The machine has 13 GB of RAM and an integrated Radeon 680M. With the editor open it swaps. Run one heavy job at a time.
- Start Unity inside a memory limit: `systemd-run --user --scope -q -p MemoryMax=9G -p MemorySwapMax=3G -- <command>`. On 2026-12-24 a build made from inside the open editor used up all memory, and Linux killed the Burst compiler and the Claude app.
- Make player builds in batch mode with the editor closed. After a build, `PC_RPAsset.asset` and `UniversalRenderPipelineGlobalSettings.asset` hold build-only data: restore them with `git checkout`.

## Audit results

"Play" = confirmed in Play mode. "Read" = confirmed in the source only.

### Phase 1 suspicions

| Suspicion | Verdict | Basis |
|---|---|---|
| Boss slams only log | Confirmed. Health 150 to 150 with the player inside the radius | Play |
| Space cancels Dragonkin and Infinian attacks | Confirmed. Space is also Jump, so jumping does it by accident | Read |
| Whole roll is invincible | Confirmed. 0.97 s; all four damage sources check `IsRolling` | Play |
| README says Space rolls | Confirmed. Only Left Alt rolls, Space jumps | Read |
| Gamepad cannot attack, block, roll or lock on | Confirmed. Pause and inventory have no pad button either | Read |
| No lock-on target cycling | Confirmed. The lock also ignores walls | Read |
| Roll clips fire an event with no receiver | Partly. The four clips that do are not in any controller | Read |
| Blocking is free and total | Confirmed. 180 degree arc at every damage source | Read |
| Duplicated combat code | Confirmed, with small differences between copies | Read |

### Phase 3 suspicions

| Suspicion | Verdict | Basis |
|---|---|---|
| Post-processing off, no Volume | Confirmed in all four levels | Play |
| No baked lighting data | Confirmed. No probes either. All 226 to 241 lights per level are realtime | Read |
| Knight normal maps inverted | Very likely, from the file names, a pixel test and one builder's reading of a render. The user should judge the images | Measured |

### New problems

1. Fixed before the upgrade: 13 `.meta` files contained committed merge-conflict markers. Unity uses the first GUID in all 13 (checked with `AssetDatabase.AssetPathToGUID`), and that is the one assets reference. Three stale override targets in `Prologue.unity` point to a second GUID.
2. Enemy weapon colliders start enabled.
3. Each Dragonkin wing has 9 damage colliders with separate hit guards, so one swing hits many times (confirmed in Play mode).
4. AoE damage applies twice, because the shield is a second collider (confirmed in Play mode).
5. The Animator has no `HitBlock` or `EndRoll` parameter, so a block has no reaction.
6. Rolling out of an attack does not close the sword hitbox or reset root motion.
7. A roll pressed during a roll is dropped (`PlayerRoll.ForceEndRoll` clears the buffer).
8. Loading a save does not restore the checkpoint; dying then sends the player to the default spawn.
9. Attack, roll and lock-on still react while menus are open. Pause and inventory can unpause each other.
10. Look sensitivity is saved but never applied.
11. Six arena torch lights are Directional, so they light the whole level orange.
12. About 20 other normal maps test as DirectX format with no flip, including the three bosses. Render each one before flipping it.
13. In the Present and Future arenas the fog ends in a hard line against the sky.
14. Prologue and Past look almost identical.
15. 15 import errors: 5 unused text files named `.mat`, 8 broken Nature prefabs, 2 null references inside Unity packages. None appear in Play mode.
16. The Present boss, and sometimes the Future boss, floats above the arena floor.

### Runtime checks

- Roll: `IsRolling` lasts 0.97 s and is always ended by the timer, never by the animation event. `IFramesActive` runs from 0.20 to 0.55 s (0.35 s), but no damage code reads it.
- AoE hits twice, through the shield and the player's own collider. Infinian self AoE took 200 instead of 100, the ground AoE 400 instead of 200 (Prologue values).
- Dragonkin wing swings landed 0 to 13 hits of 20 each, so 0 to 260 damage against 150 player HP. Why some swings missed is unknown.
- Knight normals: with the green channel flipped, the crease on the breastplate disappears. Not settled by eye yet. See `Screenshots/before/check-knight-normal-*.png`.
- Test code: `AgentScripts/Phase0Checks.cs`.

### Performance baseline

Editor only. The game caps itself at 60 fps, so the measured 17 to 22 ms per frame is mostly the cap. The usable number is the cost of one 1920x1080 render: 18 to 73 ms depending on the view, Past slowest. Runs differ by up to 2x, so smaller changes are noise.

### Not covered

Levels were opened directly, not played through from Main Menu. No player build was made. Nobody has judged game feel.

## Phase 0.5 results (Unity 6000.7.1f1)

- Compiles with 0 errors. No pink materials (101 materials, 5 scenes). Fixed for 6.7: `Crystal.shader` cluster light keywords and two renamed find calls in the save scripts.
- All four levels and Main Menu match the Phase 0 screenshots, apart from character poses.
- Editor checks with simulated input passed: New Game, move, attacks, roll, block, heal, lock-on, bonfire save, Load Game, one regular enemy, the Present and Future bosses.
- Linux development build (Mono, 5 scenes): 0 errors, 6 warnings, 1.23 GB. All 5 scenes ran without exceptions at about 60 fps, and brightness is within 3 of 255 of the editor.
- The reviewer found nothing serious.
- Build checks with simulated input: the Prologue boss approaches, casts, kills the player, and the story then loads Present. Load Game works. Every enemy in all levels stands on the NavMesh.
- The build logs `Failed to create agent because there is no valid NavMesh` once per Prologue load; the editor does not. Source unknown, no effect found.
- One regular Future enemy attacked for 20 s from 3.5 m and did no damage. Cause unknown; check it with the shared damage path (1a).
- Not tested: a release or IL2CPP build, gamepad, audio, the Past boss, killing the Prologue boss.
- The test player contains the Pipeline server. Do not ship that build.
- Later warnings from Unity: Read/Write is off on 4 meshes and pre-baked collision on 52; future versions stop fixing this during the build.
- `ProjectSettings/EntitiesClientSettings.asset` is left over from the removed package. Harmless; delete it when the user agrees.
- `DefaultVolumeProfile.asset` now has SSR and Surface Cache settings. Adding either renderer feature in Phase 3 turns the effect on at once.
- Lock-on can target an enemy's weapon collider, because it accepts any collider on the enemy layer. Old bug; fix with 1f.

## Plan

Effort: S, M, L. Risk: chance of breaking something that works.

| # | Work | Effort | Risk |
|---|---|---|---|
| 0.5a | Clean the 13 `.meta` files, keeping the first GUID | S | Low |
| 0.5b | Install 6000.7.1f1, upgrade, update packages, compare screenshots | M | Medium: `Crystal.shader` uses `_FORWARD_PLUS`, deprecated after 6.0 |
| 1a | Shared damage path: one resolver for i-frames, block and single hit; reviewer check | M | Medium |
| 1b | Apply slam damage; start weapon colliders disabled; add the missing `HitBlock` and `EndRoll` parameters; remove the Space cancel and add a safe timeout for stuck attacks | S | Medium: the Space cancel may hide attacks that never end |
| 1c | Boss base class | M | Medium: serialized fields and animation events must survive |
| 1d | Real i-frame window, roll buffer, roll-cancel cleanup | S | Medium: makes the game harder |
| 1e | All input through Input Actions, with full gamepad support | L | Medium |
| 1f | Lock-on cycling and line of sight | S | Low |
| 1g | Save, checkpoint and menu-state bugs (8, 9, 10) | S | Low |
| 2a | Hit feel, then poise, block stamina, guard break and parry | L | Medium |
| 2b | Animated healing | S | Low |
| 2c | Enemy behaviour and attack turns | L | Medium |
| 2d | Boss second phases and combos | L | High |
| 2e | Balance values in ScriptableObjects | M | Low |
| 3a | Normal map flips, arena lights, post-processing and one Volume per era | M | Low: the biggest visual gain for the effort |
| 3b | GI comparison, probes, shadows and fog, one test room per era | L | Medium: weak GPU |
| 3c | VFX, HUD and menus | L | Low |
| 4 | Asset table, then one enemy end to end | L | High |

## Open questions

- Blender is not installed (not on PATH, in pacman or in flatpak). Claude's Blender tools are present but need it. Needed only in Phase 4.

- Should Space roll and jump move to another key, or should the README change?
