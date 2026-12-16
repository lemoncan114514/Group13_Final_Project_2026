# Levels + menu (wizzrizz / 李裕華)

First-person shooter, Unity 6000.3.14f1. Game title on the menu: **蟲出清大 BUG OUT!** (a lab accident at NTHU turns bugs into monsters).
Three multi-floor levels joined by elevators; every scene change fades through black.
The three-level layout, stairs and elevators were first built by Jeffrey (commit 820d048); levels are owned by wizzrizz from here.

## What is here
| Path | What |
|---|---|
| `Assets/Scenes/MainMenu.unity` | Title (開始遊戲 / 遊戲規則 / 離開), rules screen, victory screen with run time + best record, menu music |
| `Assets/Scenes/Level1.unity` | **化工館**: elevator lobby → main lab (culture tank, red benches) + storage room → stairs → 2F balconies over the lab → chem store (MP5) → office → elevator |
| `Assets/Scenes/Level2.unity` | **綜合大講堂**: arrive on 2F → balcony seats + projection room (MP5) → stairs down → lecture hall (desk rows, stage) → backstage → elevator |
| `Assets/Scenes/Level3.unity` | **生科館**: specimen hall (3 culture tanks) → 2F labs → roof → boss arena; the elevator opens only after the boss dies → victory |
| `Assets/Scripts/Levels/` | `Elevator`, `SceneFader`, `MainMenu`, `PlayerSpawn`, `Medkit`, `LevelExit`, `UIButtonFx`, `MenuAmbience` |
| `Assets/Scripts/Levels/Editor/LevelBuilder*.cs` | Generates all four scenes, the level prefabs and materials (see below) |
| `Assets/Scripts/Levels/Editor/LevelDesignTests.cs` | Level-design rules (EditMode tests) |
| `Assets/Prefabs/Levels/` | `Elevator`, `Medkit`, `LevelExit`, `PlayerSpawn` |
| `Assets/Materials/Levels/` | Level materials, floor tile, `UI/` menu sprites (from the Figma file) |

## Rebuilding
The scenes are generated, so change `LevelBuilder.cs` / `LevelBuilder.Levels.cs`, not the scenes, then run:
- **Tools > Levels > Build All**: menu + Level1-3. **Overwrites those four scenes.**
- **Tools > Levels > Build Levels 1-3 (keep menu)**: levels only.

Hand edits made in those scenes are lost on rebuild. If you need to place something by hand, tell wizzrizz so it goes into the builder.

## Difficulty curve (answer to the TA feedback "the game is too hard")
| Level | Enemies | Total enemy HP | Medkits | New this level |
|---|---|---|---|---|
| 1 化工館 | 13 (grunt, minion, 2 ranged) | 580 | 2 | basics; ranged bugs appear one at a time upstairs |
| 2 綜合大講堂 | 17 | 990 | 2 | 巨甲蟲 (brute) in the hall, 放屁蟲 (toxic) |
| 3 生科館 | 16 + boss | 900 + 1200 | 5 | 巨角蟲后 (boss) on the roof |

Rules kept by `LevelDesignTests` (Test Runner > EditMode):
- **Safe arrival:** no enemy can get within its detection range (+1 m) of the arrival elevator, even at the far end of its patrol (`patrolRadius` + 2 m NavMesh snap). Enemies notice the player by horizontal distance only, through walls and floors, so this also covers the floors above and below. The builder's `KeepArrivalQuiet` shrinks or switches off the patrol of enemies that would break this (Level 1: 1, Level 2: 6, Level 3: 14 of 16), so in Level 3 most bugs wait in place until you come near. `Arrival_StaysQuietWithLiveEnemies` checks it with live enemies for 6 seconds.
- **Rising difficulty:** total enemy HP, boss included, goes up from Level 1 to 2 to 3, and every level has a medkit. Level 3's regular bugs (900 HP) are slightly lighter than Level 2's (990) on purpose, so players reach the boss with health and ammo left.
- **Gradual types:** Level 1 has only grunts, minions and ranged bugs; brute and toxic arrive in Level 2; the boss only in Level 3.

These tests check structure. Whether it actually feels fair is decided by playtests.

## Level design rules
- **Red = cover.** Every waist-high object that blocks bullets is red; the rules screen teaches "躲到紅色掩體後". Keep new cover red.
- **Green = the way out.** Green floor arrows follow the real NavMesh path from the arrival elevator to the departure elevator. The departure elevator's light is red while locked and turns green when it is ready; the arrival elevator is always green.
- Doorways 4 m, corridors ≥ 3.5 m, stairs 3 m wide, floors 4 m apart (NavMesh agent radius 0.5).

## How to hook things up
- **Player (mklin)**: player root tagged `Players`. `PlayerSpawn` moves it into the arrival elevator; `Medkit` calls `PlayerHealth.Heal(float)` (30 HP). `SceneFader` carries health and the weapon inventory between levels.
- **Enemies (SwaggyT)**: the builder places your prefabs from `Assets/Prefabs/Enemies/` (`Enemy(...)` calls in `LevelBuilder.Levels.cs`). The Level3 elevator waits for `Enemy_Boss` to die.
- **Audio (Hazard)**: UnityEvents to hook sounds on: `Elevator.onDoorsOpening`, `onDoorsClosing`, `onDeparting`; `Medkit.onPickedUp`; `UIButtonFx.onHover` on each menu button. Menu music is the `Music Player` object (`BGM_MainMenu`), now created by the builder.
- **Scene changes:** always through `SceneFader.Load(sceneName)`. On player death you can return to the menu with `SceneFader.Load("MainMenu")`.
- **Run timer / best time**: `MainMenu.StartGame()` starts it, the Level3 elevator (`finishRun`) stops it. Best time is stored in PlayerPrefs key `BugOut_BestTime`.

## Rules screen
Controls follow `Assets/Scripts/Player/PlayerInputSystem.inputactions`: WASD 移動, 滑鼠 轉視角／瞄準, 左鍵 射擊／揮棒, 1~9／滾輪 換武器, R 換彈, 空白鍵 跳躍, Esc 暫停. If the bindings change, update `rows` in `BuildMainMenu()`.
The 放屁蟲 and 巨角蟲后 icons are tinted copies of the brute icon until real 2D art exists.

## Changes outside my folders
- `ProjectSettings/EditorBuildSettings.asset`: MainMenu (0), Level1 (1), Level2 (2), Level3 (3), written by the builder.
- Tags / layers / collision matrix: **not touched**.
