# AmberKeep

A third-person action RPG and Souls-like experience developed in Unity 6, featuring precision melee combat, stamina management, temporal level progression, custom boss encounters, and an itemized progression system.

Developed as the final project for the **Video Game Programming** university course at the **University of Udine (Uniud)** by **Tommaso Trentin** and **Leonardo Ciscato Pajello**.

---

## Overview

Deep within the fortress of Amber Keep, its lord unearthed an ancient crystal of immense power. Corrupted by greed, he shattered the Amber Crystal, splintering the citadel across time. While one shard remained trapped in the past with the lord, the remaining fragments were scattered through the ages.

Players assume the role of an armored champion traversing three interconnected temporal eras—**Present** (a decayed ruin), **Future** (an overgrown realm where flesh and stone fuse into amber), and **Past** (the citadel at the height of its corruption)—defeating formidable guardians to restore the crystal and mend the fractured timeline.

---

## Core Gameplay & Mechanics

### Combat System
* **Light Attack Combos:** Fluid three-hit sword combination with input buffering and state verification.
* **Heavy Attacks:** High-stamina, high-damage charged strikes to stagger defensive enemies.
* **Shield Blocking:** Active guard stance that mitigates incoming frontal physical damage.
* **Dodge Roll & Invulnerability Frames:** Directional evasion with dedicated i-frame windows, capsule collider height reduction for under-sweep clearance, and recovery cooldowns.
* **Stamina Management:** Balanced resource consumption for attacks, rolls, and blocks, governed by delay timers and regeneration rates.
* **Target Lock-On:** Cinemachine-driven dynamic locking with automatic camera orientation, target cycling, and screen-space distance tracking.
* **Healing Charges:** Limited-use flask system restored at checkpoints and bonfires.

### World & Temporal Level Progression
* **Multi-Era Architecture:** Four playable scenes detailing the progression of the keep: `Prologue`, `Present`, `Future`, and `Past`.
* **Bonfires & Checkpoints:** Interactive resting sites that refill health and healing charges, persist game state, and serve as respawn coordinates upon death.
* **Interactive Citadel Mechanics:** Lever-operated gates, unlockable shortcut doors, and sealed boss arena fog gates.
* **Narrative Sequences:** Illustrated story sequence slides bridging narrative transitions across time periods.

### Collectibles & RPG Stat Progression
* **ScriptableObject Data Model:** Modular collectible system granting persistent passive enhancements upon pickup.
* **Dynamic Attribute Scaling:** Real-time recalculation of maximum health, maximum stamina, stamina recovery rate, damage multipliers, damage mitigation, healing potency, extra flask charges, and expanded dodge windows.
* **Responsive UI Elements:** Health and stamina HUD bars dynamically resize their pixel dimensions in proportion to accumulated stat upgrades.

---

## Boss Encounters & AI

| Boss Encounter | Era / Setting | Combat Style & Capabilities |
| :--- | :--- | :--- |
| **Prologue Lord** | Prologue | Introduces core combat mechanics through a scripted narrative duel. |
| **The Skeleton Lord** | Present | Relentless physical aggressor equipped with aggressive charge slams, sweeping melee strikes, and ranged spit projectiles. |
| **Infinian (The Caster)** | Future | Four-armed sorcerer wielding quad-hand projectile barrages, a high-damage chest-focused beam, close-range area-of-effect bursts, and delayed ground detonations. |
| **Amber Dragonkin** | Past | Winged final boss combining dual-wing sweep hitboxes, airborne impact slams, and homing projectile attacks. |

---

## Technical Stack & Systems

* **Game Engine:** Unity 6 (`6000.0.74f1`)
* **Render Pipeline:** Universal Render Pipeline (URP) with custom post-processing and volume profiles.
* **Input Architecture:** Unity New Input System (`com.unity.inputsystem`), supporting seamless runtime switching between Keyboard/Mouse and Gamepad.
* **Camera Architecture:** Cinemachine 3 (`com.unity.cinemachine`), leveraging multi-priority virtual cameras with smooth look-at dampening for lock-on and free-look states.
* **AI & Navigation:** Unity AI Navigation (`com.unity.ai.navigation`) featuring NavMesh pathfinding, distance-based state machines, and animation event synchronization.
* **Audio Engine:** Dynamic surface-aware footstep detection (utilizing downward raycasts and tagging to discern between stone and wood materials), pitch randomization, and contextual music management.
* **Persistence Layer:** PlayerPrefs-backed save system storing active scene, player coordinates, rotation, activated environment levers, and collected items.

---

## Controls

### Keyboard & Mouse

| Action | Input Mapping |
| :--- | :--- |
| Move | W / A / S / D |
| Camera Look | Mouse Movement |
| Light Attack | Left Mouse Button |
| Heavy Attack | Left Shift + Left Mouse Button |
| Block | Right Mouse Button (Hold) |
| Roll / Dodge | Left Alt / Space |
| Lock-On Target | Q / Middle Mouse Click |
| Interact (Bonfire, Doors, Levers, Items) | E |
| Use Healing Flask | R |
| Inspect Collectibles / Inventory | Tab |
| Pause Menu | Escape |

### Gamepad

| Action | Input Mapping |
| :--- | :--- |
| Move | Left Stick |
| Camera Look | Right Stick |
| Interact / Context Action | Button South (A / Cross) / Button West (X / Square) |
| Use Healing Flask | Button North (Y / Triangle) / D-Pad Up |
| Lock-On Target | Right Stick Click (R3) |
| Pause Menu | Start / Menu Button |

---

## Repository Structure

```
AmberKeep/
|-- Assets/
|   |-- Animations/             # Character, enemy, and boss animation clips and controllers
|   |-- Castle/                 # Environment geometry, modular room prefabs, and props
|   |-- Footsteps - Essentials/ # Sound assets categorized by surface material
|   |-- Materials/              # Custom materials and PBR shader assignments
|   |-- Models/                 # 3D meshes for characters, monsters, and weapons
|   |-- Prefab/                 # Interactive objects (Bonfires, Doors, Levers)
|   |-- Scenes/                 # Level scenes (Main Menu, Prologue, Present, Future, Past)
|   |-- Scripts/                # Core combat, enemy AI, boss logic, and character controllers
|   |-- Settings/               # URP configurations, quality settings, and volume profiles
|   |-- UI/                     # HUD, canvas scripts, save systems, audio, and collectible data
|   `-- VFX/                    # Particle effects, projectile visuals, and impact effects
|-- Packages/                   # Package manifest and dependency declarations
`-- ProjectSettings/            # Engine configuration, tag/layer managers, and input bindings
```
---

## Authors & Credits

* **Tommaso Trentin** - [GitHub (@T-m-m-s)](https://github.com/T-m-m-s)
* **Leonardo Ciscato Pajello** - [GitHub (@LeonardoCiscatoPajello)](https://github.com/LeonardoCiscatoPajello)

Developed for the **Video Game Programming** course at the **University of Udine (Uniud)**, Academic Year 2025/2026.

<small><em>This prototype was developed in approximately three weeks alongside concurrent university exam sessions, meaning certain mechanics, balancing, and edge cases remain in an unpolished state.</em></small>

