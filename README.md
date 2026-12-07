# Grand Line — Warehouse Showdown

A local, single-player Unity arena fighting game: **Gear 4 Snakeman Luffy vs. hybrid Kaido**, inside your supplied Blender warehouse environment. Includes a playable boss battle and a Watch Battle mode that runs the encounter automatically.

## Play

Double-click **Play.cmd**, or run **Build/GrandLineArena.exe**. Keep the executable beside its `_Data` folder and the other build files.

Choose **Enter the Arena** to control Luffy, or **Watch the Battle** for the automatic fighting sequence. The title screen also exposes **Settings** and a **Difficulty** switch (Easy / Normal / Hard).

| Input | Action |
|---|---|
| WASD / arrow keys / left stick | Move |
| J / left mouse / gamepad A | Quick punch combo |
| K / right mouse / gamepad X | Heavy attack; costs 18 stamina |
| Space / gamepad B | Dodge; costs 24 stamina, briefly invulnerable |
| Shift / gamepad LB | Guard; reduces damage and consumes stamina when hit |
| E / gamepad Y | Jet Culverin; costs 25 Haki, 7-second cooldown |
| Q / gamepad RB | King Cobra finisher; costs 100 Haki |
| C + mouse | Orbit camera |
| Mouse wheel | Zoom camera |
| Escape / gamepad Start | Pause / resume |
| F1 / gamepad Back | Controls |
| O | Settings |
| M | Toggle audio |
| R | Rematch after a battle |

Land hits to charge Haki. Kaido warns his attacks with a pulsing ground ring. He becomes faster and gains a targeted slam below half health. Defeat him before the 180-second timer ends. Damage numbers, the combo timer, guard shield, dodge trail, low-health vignette and hit-stop keep every exchange readable.

## Edit in Unity

Open **UnityProject** in Unity Hub using **Unity 6000.3.30f1**. Open `Assets/Scenes/Rooftop.unity` and press Play. The **Grand Line** menu rebuilds the scene/assets or the Windows executable.

The game uses Unity's built-in render pipeline and legacy Animation components; no paid packages or external runtime services are required. `ArenaGame` owns the encounter, `Fighter` owns fighter state and clip playback, `CombatRules` contains hit/guard/boundary rules, `ArenaEffects` handles effects, and `ArenaHUD` draws the interface.

## Blender ↔ Unity bridge

The project ships with a live bridge between the editable Blender files and the Unity prefabs.

**Grand Line → Blender Bridge** opens an editor window with:

- **Open Luffy / Kaido / Warehouse .blend** — launches Blender with the editable source.
- **Sample preset motion** — runs `tools/blender_bridge.py --sample`, which reads the supplied mocap preset library and writes `mocap-library.json`.
- **Export all to Unity** — retargets the sampled motion onto both rigs, authors the clips, saves the `.blend` files, exports `Luffy.fbx` / `Kaido.fbx` and writes `blender-bridge.json`.
- **Start live bridge** — starts Blender in watch mode. Saving a `.blend` re-exports the matching character; the Unity watcher sees the new status file and automatically reimports and rebuilds prefabs.
- **Sync now** — forces a reimport/prefab rebuild without touching the scene.

Run the pipeline manually from the repository root:

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup -P tools\blender_bridge.py -- --sample
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup -P tools\blender_bridge.py -- --export all
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup -P tools\blender_bridge.py -- --watch
```

### Clips

Each fighter imports **15 clips** (30 total):

`Idle` (authored), `Run` (authored), `Guard` (authored), `Hit` (authored), and preset-driven `Punch`, `Combo`, `Heavy`, `Gatling`, `Special`, `Finisher`, `Roar`, `Down`, `Intro`, `Victory`, `Taunt`.

The preset-driven clips come from the supplied Rokoko Combat/Magic, Superhero and MARTIAL-ARTS motion sets. Motion is retargeted by direction rather than by copying a full skeleton, because Snakeman arms and Kaido's digitigrade legs differ from the mocap rig. Root travel is removed, weight shifts and vertical bob are kept, and planted feet are ground-clamped. Luffy's helper feet are synchronized to the deforming `BN_Cal` chain. Punch and mace ranges include windup, contact and follow through. `Gatling` uses longer shadow-boxing and sword-fighting windows with four separately timed hits. `CombatMotion.cs` records the measured contact phases; damage and effects follow those phases even when boss tempo changes. Attack inputs buffer briefly so a new strike can start as the previous animation ends.

## Supplied assets

- `Blender/Luffy_Combat.blend`, `Blender/Kaido_Combat.blend`: editable character rigs with the full 15-clip action set.
- `Blender/Warehouse_Optimized.blend`: the supplied warehouse's actual floor, walls, windows, pillars, lamps and beams, normalized into the playable arena. The roof and camera-side walls cut away temporarily so the fight stays visible. Central loose props are cleared from the combat area.
- `StreamingAssets/Vid 1.mp4`, `Vid 2.mp4`: the supplied effect videos, played additively on impact quads during specials and finishers.
- All original files in `C:\Users\anish\Documents\blender models` remain unchanged.

`tools/blender_bridge.py`, `tools/audit_assets.py`, `tools/sample_motion.py`, and `tools/prepare_assets.py` make the pipeline reproducible with Blender 5.3. Paths are defined at the top of the scripts. Run them from this repository folder. The second city scene and other roster characters are not included in this focused Luffy–Kaido encounter.

## Verification

`ArenaBuilder.Validate` checks dodge immunity, guard reduction, hit range, misses, arena bounds, both rigged character prefabs, all 30 clips, preset arm motion, Luffy's deforming leg motion, helper-foot synchronization, seamless locomotion looping, and the supplied warehouse floor. It writes `validation.txt`.

Runtime checks:

- `--smoke-test` auto-fights for 45 seconds and writes `runtime-smoke.json`.
- `--capture` / `--capture-title` save `Screenshots/battle.png` and `Screenshots/title.png`.
- `-batchmode -nographics --scenario-check` runs production-code combat scenarios, including windup and successive Gatling contacts, and writes `combat-scenarios.txt`.
- `--movement-check` drives a four-direction walk and saves `Screenshots/walk-0.png` through `walk-3.png`.

The battle camera follows the side of the line between the fighters, stays inside the warehouse, and keeps both characters visible. Kaido's original root-level club bone is attached to his right hand in the converted Blender rig.

Luffy's locomotion animates the mesh's segmented `BN_Cal` leg chains. The parallel helper legs follow the same motion so his feet, sandals and shorts stay attached. Movement faces the direction of travel, controls are relative to the camera, and animation speed follows actual movement speed.

## References and provenance

This is an unofficial fan prototype using the locally supplied character assets (the folders identify GloomModels), animation, architecture and effects. Original asset and character rights remain with their respective owners. No commercial redistribution rights are implied.

Design research: [One Piece: Burning Blood](https://www.bandainamcoent.com/games/one-piece-burning-blood) informed the Haki-driven duel and impact emphasis; [One Piece: Pirate Warriors 4](https://en.bandainamcoent.eu/one-piece/one-piece-pirate-warriors-4) informed the scale contrast and signature attacks. These are design references, not claims that this prototype matches their production scope. Impact audio is synthesized locally.
