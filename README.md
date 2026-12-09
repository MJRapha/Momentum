# Momentum

**Speed is your weapon.** Momentum is a first-person movement action game built in Unity:
wall-run, grapple, slide and dash through levels, and hit enemies harder the faster you move.

## Features

- **Movement:** sprint, double jump, wall-run and wall-jump, grapple hook with slingshot momentum,
  slide (faster on slopes), air dash, coyote time and jump buffering.
- **Momentum combat:** melee damage scales with your speed. Heavy hits knock enemies back,
  pop big damage numbers and freeze time for a split second.
- **Enemies:** Grunts (melee, telegraphed swings), Shooters (keep distance, dodgeable shots) and
  shielded Guardians (block slow frontal hits - slide, dash or flank them), all with NavMesh
  path-finding.
- **Boss:** *The Warden* guards the end of Level 2 with ground-slam shockwaves, projectile volleys
  and enemy reinforcements, and gets faster when enraged.
- **Two levels:** *First Steps* (wall-run, grapple, jump pad) and *Slide & Dash*
  (slide tunnel, dash gaps, speed ramp, boss fight). Each has checkpoints, a run timer and a saved best time;
  finishing a level unlocks the next.
- **Menus:** main menu with level select, pause menu, settings (mouse sensitivity, field of view, volume).
- **Game feel:** HUD with health, speed and predicted damage; speed-based FOV, wall-run camera tilt,
  screen shake, debris and sound effects (synthesized in code, no audio files).

## Controls

| Action | Key |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Jump / double jump / wall jump | Space |
| Sprint | Left Shift |
| Slide | C (or Left Ctrl) |
| Dash | Q |
| Grapple (hold) | Left mouse button |
| Attack | Right mouse button |
| Pause | Esc |
| Restart level | R |
| After finishing: next level / main menu | N / M |

## Running the project

1. Install **Unity 6000.2.8f1** (via Unity Hub).
2. Clone this repository and open the folder in Unity Hub (**Add > Add project from disk**).
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

To build the game: **File > Build Profiles**, make sure `MainMenu`, `Level_01` and `Level_02` are
checked (in that order), choose your platform and click **Build**. Build into a folder outside the
project (for example `../MomentumBuild`).

## Project layout

```
Assets/
  Scenes/                  MainMenu, Level_01, Level_02
  MomentumAssets/
    Materials/
    Scripts/
      PlayerMovementController.cs   movement (run, jump, wall-run, slide, dash)
      GrappleHookController.cs      grapple hook
      MomentumMeleeAttack.cs        speed-scaled melee attack
      PlayerHealth.cs, CameraLook.cs, MomentumHUD.cs, ...
      Enemies/      EnemyBase, EnemyGrunt, EnemyShooter, EnemyGuardian, EnemyBoss, NavMeshBaker, ...
      Level/        LevelManager, LevelCatalog, LevelGoal, JumpPad
      UI/           MainMenu, PauseMenu, GameSettings, MenuUI
      Feedback/     sound synthesis, camera effects, damage numbers, debris
      Editor/       level and scene builders (Momentum menu)
```

## Editor tools

The **Momentum** menu in the Unity editor generates content from code:

- **Build Level 01 / Build Level 02:** regenerate a level scene from scratch.
- **Build Main Menu:** regenerate the main menu scene and put it first in the build list.
- **Add Health & Respawn / Add HUD / Add Enemies / Add Pause Menu To Scene:** add those systems to
  any scene without touching existing objects.
- **Build Gray-Box Test Level:** a small sandbox for testing movement.

To add a level: create its scene, add it to **File > Build Profiles**, and add a line to
`Assets/MomentumAssets/Scripts/Level/LevelCatalog.cs`.

## Credits

Created by **MJRapha**.
