# Pharaoh Runner • Enhanced Edition

A 2D Unity runner set on a bridge above the Nile. Run through a layered sunset, collect gold and use a second jump to clear urns, spikes and obelisks. This local edition builds on [the original project](https://github.com/eslams3dawi/Pharaoh-Runner-Game) at `b03d343`.

![Enhanced menu](docs/home.png)

[شرح المشروع وأسئلة المناقشة بالعربي](DISCUSSION-AR.md)

## Play on Windows

[Download the enhanced Windows game (70 MB)](https://raw.githubusercontent.com/eslams3dawi/Pharaoh-Runner-Game/enhanced-edition/Pharaoh-Enhanced.zip)

Extract the complete **Pharaoh-Enhanced.zip** and open **Endless Runner Pharaoh.exe** inside the extracted folder. The repository's `output/` is the unchanged original. To build the enhanced version from this checkout, use PowerShell with a stable .NET SDK 8 or later installed.

```powershell
./Build-Enhanced.ps1
& './Build/Pharaoh/Endless Runner Pharaoh.exe'
```

This compiles the game scripts with Roslyn against the bundled Unity Mono assemblies, copies the original Windows player and adds the new StreamingAssets. It preserves the original serialized field order. Changes to scene data, prefabs, plugins or engine versions require a full Unity build. For editor work use Unity 6000.6.9f1 and open `Endless Runner Pharaoh/Assets/EndlessRunner/Scenes/EndlessRunner.unity`. The enhanced UI is created at runtime.

| Input | Action |
| --- | --- |
| Enter | Start or retry |
| Space / Up | Jump, then press again in the air |
| P / Esc | Pause or resume |
| M | Toggle sound |
| R | Retry from the results screen |

![Shield active](docs/play.png)

Time awards 10 points per second, increasing to 20 at 100 points. Coins add five each. Speed caps at 13 units per second. A shield absorbs one hit within nine seconds. The magnet attracts coins for seven seconds. Losing focus pauses the run. The personal record and sound preference persist locally.

## Check the game

```powershell
./Build-Enhanced.ps1 -Smoke -Destination ./Build/Smoke
Start-Process './Build/Smoke/Endless Runner Pharaoh.exe' -ArgumentList '-screen-fullscreen 0 -screen-width 1024 -screen-height 576 -logFile smoke.log' -WorkingDirectory (Resolve-Path './Build/Smoke').Path -Wait
Select-String -Path './Build/Smoke/smoke.log' -Pattern '^PASS |^FAIL |SMOKE COMPLETE|Exception'
```

The test player runs nine checks and exits. Expect nine PASS lines and SMOKE COMPLETE. The test build ignores keyboard input and skips record writes. The supplied player can log URP warnings about stripped post-processing shaders. The effects here use sprites.

## Source map

Under `Assets/EndlessRunner/Scripts`, the partial class keeps the existing scene component and splits the code by task.

- `EndlessRunnerGame.cs` binds scene objects and scrolls the bridge and items.
- `RunnerLoop.cs` handles input, waves, scoring, power-ups and retries.
- `RunnerMenu.cs` builds menus, buttons and the HUD.
- `RunnerEffects.cs` animates the runner, landscape, shield and pooled particles.
- `RunnerArt.cs` draws indexed pixel sprites and loads the generated Nile background.
- `RunnerPlayerEvents.cs` and `RunnerCoin.cs` receive 2D trigger events.
- `RunnerSmoke.cs` contains the player checks behind the RUNNER_SMOKE flag.

The runner frames, palm sprites, bridge, coin, urn and audio come from the source project. The Nile panorama was generated for this edition. The new item icons and hazards are defined in code.
