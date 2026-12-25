# AmberKeep revamp notes

Read this first in a new session, then continue from the next approved phase.

## Status

| Phase | State |
|---|---|
| 0 Audit | Done and approved, branch `audit` |
| 0.5 Upgrade to Unity 6.7 LTS | Done on `upgrade-6.7` (6000.7.1f1). Restore point: tag `pre-upgrade` |
| 1 Foundations | Done on `revamp` (2026-12-25), tag `phase-1`, waiting for the playtest |
| 2 to 4 | Not started. Paused before Phase 2 at the user's request (usage) |

## Decisions

- 2026-12-24: `com.unity.pipeline` 1.2.0 added and Unity CLI updated to 1.4.0, both approved by the user.
- 2026-12-24: `Assets/_LocalAssets` and the other git-ignored asset folders are leftovers of early test models (user, "99% sure"). The castle kit once lived there and is now in `Assets/Castle`; the audit found no castle asset missing.
- 2026-12-24: the project stays unlinked from Unity Cloud (`--no-cloud`). The user allowed accepting the Unity Editor Software Terms for 6000.7.1f1 if the editor asks.
- 2026-12-24: `com.unity.charactercontroller` removed (user left the choice to Claude). It is the DOTS package; nothing used it. The player uses the built-in `CharacterController`.
- 2026-12-24: the user allowed going on to later phases without waiting for an OK while away. Not covered: pushing, new packages, downloads, deletions. Game feel still needs a playtest.
- 2026-12-25: the user approved going from Phase 1 straight through Phase 2 and Phase 3. At the end of each phase: back it up, then send a phone notification. Also notify when a decision is needed. Phase 4 is not approved. Pushing, packages, downloads and deletions still need a yes.
- 2026-12-25: a backup is a git tag (`phase-N`), a `git bundle` of all branches and tags in `~/Documents/AmberKeep-backups/`, and the phase's playable build. It stays on this machine.
- 2026-12-25, Prologue boss (user's design): it cannot be beaten. At 1 HP it gives the player a permanent +25% max health item, becomes immortal, and kills the player with an arena blast that nothing avoids. The story then goes on to Present.
- 2026-12-25: a dead enemy's attacks and spells do no damage. Mob attack ranges are to follow the real weapon reach; stock attack animations may be redone.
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

## Phase 1 results

Nothing has been pushed. Playable build: `Builds/phase-1b/AmberKeep.x86_64` (from e43af5c, no Pipeline server). It was only started and left at the menu; the same code was tested in `Builds/phase-1b-test/`. The `-test` builds contain the Pipeline server: do not share them. `Builds/phase-1/` is the older build from 0e02b7e.

### What changed

- **Damage:** every hit goes through `PlayerStats.ReceiveHit` (dead, i-frames, block, damage). Slams do damage; an area attack or a wing swing hits at most once.
- **Bosses:** common base `BossAI`. Attacks that never finish recover alone, and Space no longer cancels them.
- **Roll:** invincible for 0.36 s, from about 0.2 s in, instead of the whole 0.97 s. A roll pressed during a roll is kept. Rolling closes the sword hitbox. A block now has a reaction.
- **Input:** everything goes through `StarterAssets.inputactions` and `GameInput`, with full gamepad support and menu focus. Space stays jump and the README now says Left Alt rolls. Pad camera speed went from 300 to 180 degrees per second.
- **Lock-on:** needs line of sight, switches with the mouse wheel or right stick, and moves to the next enemy after a kill.
- **Saves and menus:** loading restores the bonfire, menus no longer unpause each other, mouse sensitivity works, and Main Menu focuses Load Game when a save exists.
- **Enemies:** weapons keep moving off screen, root motion is off on regular enemies (it pushed Swordman and Monster out of range so they never attacked), and dead enemies fire no attack events or damage, spells already in the air included.
- **Prologue boss:** at 1 HP the player gets Lord's Broken Seal (+25% max health), the boss becomes immortal and a full-arena blast kills the player (`PrologueLastStand.cs`). Quitting during the 3 s charge without Save And Exit loses the reward until the boss is at 1 HP again.
- **Mob attacks:** all six hit from where they stop. `attackRange` old to new: Swordman 2.5 to 2.1, Warrior 3.5 to 2.7, Axe_knight 3.5 to 3.2, Paladin 3.5 to 2.3; Skeleton_Axe 2.5 and Monster 3 kept. New first attack for Swordman, Paladin and Monster, new second attack for Warrior. The pause counts from the end of the swing, so mobs attack about half as often (18.5 to 22 per minute before for most, 9 to 12 now). Idles loop.

### Checks

- `AgentScripts/Phase1Checks*.cs`; each header lists its entries. Final run on e43af5c in the test player: every entry passed. `Approach` needs 90% hits and both attacks; for Amber_warrior it can pick one without clear ground and throw, then pick another.
- Frame rate at spawn / in the arena: Prologue 47/60 (51 before, one sample each, so it may be noise), Present 60/60, Future 60/60, Past 45/60.
- The reviewer found nothing serious in any round. The fixes for its last findings (walls, skipped pause, sliding, floating lunge) were tested but not reviewed again.

### Open issues

1. Amber_warrior cannot hit a player closer than about 1.7 m. Phase 2: use its old second attack (1.0 to 2.4 m) up close.
2. The Amber_warrior slam looks slightly off balance, with one foot off the ground.
3. A spell that outlives its owner's body (5 s) would do damage again. No spell does today; remember it for Phase 2.
4. Other Phase 2 items: the skeleton boss charges only from beyond 20 m; the Infinian self area attack misses at 6 m; bosses attack at spawn; Attack_2, Attack_3 and Heavy_2 can be cancelled before their hit.
5. Phase 3 interface items: the last-stand blast is a plain pink screen; its reward shares the Seal icon and its name wraps; pause has only Save And Exit and no Resume button; the selected menu entry is hard to read; Options lists only keyboard and mouse and has no sensitivity slider; long names overflow in the inventory; an empty inventory has no pad focus; `lockOnIcon` is not assigned; the tutorial panel covers the middle of the screen.
6. Not tested: a real gamepad, audio, a full playthrough, IL2CPP. Nobody has judged game feel.
7. `ProjectSettings/PackageManager.policy` is obfuscated. Find out what it is before the first push.

### Next steps

1. **Paused on 2026-12-25 before Phase 2, at the user's request, to save usage.** Wait for their word.
2. The user plays Phase 1.
3. Then start with step 1 of the Phase 2 design below.

## Phase 2 design

One builder task per step, in this order. Every number goes into a balance asset, so the user can change the feel without code.

1. **Balance assets.** One ScriptableObject for the player and one per enemy type and boss: health, damage, ranges, pauses, poise, stamina costs. Start with today's values exactly, and prove that nothing changed. Existing serialized fields keep their names; the asset fills them at Awake.
2. **Hit feel.** On a sword hit: attacker and target freeze for a moment (Animator speed, not `timeScale`, which the menus depend on), a camera impulse, a spark from the existing effects, and an enemy flinch. Heavy hits get more of each.
3. **Poise and hurt reactions.** Hits remove poise. At zero the enemy staggers, its attack is cancelled and it takes a riposte. Poise refills after a pause. The player gets a hurt reaction and knockback, is never locked in it by a second hit, and can roll out late in it.
4. **Block, guard break, parry.** Blocking costs stamina by damage. At zero the guard breaks and the player staggers. A block pressed just before the hit is a parry: no cost, and the enemy staggers. Boss slams and big spells can be blocked at a high cost but not parried.
5. **Healing.** Animated, with slow walking. The heal arrives late in the animation; a hit or a roll before that cancels it without using the charge.
6. **Regular enemies.** Line of sight, circling while waiting, one or two attackers at a time, readable wind-ups, and roles: Swordman fast and weak, Axe skeleton slow and heavy, Monster aggressive, Warrior armoured, Paladin patient, Axe knight long reach.
7. **Bosses.** Second phase at half health, chosen combos instead of random picks, limited turning during attacks, and a rest after big attacks that can be punished. The Prologue boss keeps its last stand.
8. **Balance pass.** Old and new numbers in a table, then the reviewer, a build and a backup.

## Mob animation audit (2026-12-25)

Read from the files, not watched. All six mobs are humanoid. Wind-up is the played time from state start to weapon open.

| Mob | Attack 1 | Attack 2 |
|---|---|---|
| Skeleton_Swordman | 0.65 s, a 0.87 s clip slowed 2.5 times: replace | 0.55 s: keep |
| Skeleton_Axe | 1.10 s: keep | 0.48 s: state speed 0.8 gives 0.60 s |
| Amber_monster | 0.52 s, human clip: try its own `Btl_Atk01` | 0.55 s, human clip: try its own `Btl_Atk02` or `Atk03` |
| Amber_warrior | 1.23 s: keep | 1.02 s, short reach: try `amber_warrior_attack_1_1` |
| Paladin | 0.37 s: try the player's `Attack_H_1` with enemy events | 0.55 s: keep |
| Axe_knight | 0.86 s: keep, but the 1.8 to 2.0 s cooldown is shorter than the attack | 1.36 s: keep |

- Skeleton_Swordman, Amber_monster and Paladin share the same two attack files.
- No mob has a hit reaction. Amber_monster has unused ones (`Dmg_Hit01`, `Dmg_Hit02`, `Stu01` to `Stu03`); whether they retarget to the others is untested.
- Four idles do not loop, so they probably freeze after one play.
- Unused strafe clips: `Assets/Animations/Knight/Movement/Strafe/`.
- **Licenses:** none is recorded. File paths inside the models name `MIR4` (Amber_monster) and `draugr` (skeletons), which suggests they come from commercial games. Check before any public release. Some clips carry the Mixamo take name.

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
- After the playtest: are mobs too passive now that they attack half as often, how hard does the game feel (dodge window, slams, bosses attacking at spawn), and are the lock moving on after a kill and the slower pad camera right?
