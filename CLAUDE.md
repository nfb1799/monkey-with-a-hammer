# Monkey With a Hammer (working title)

Reverse tower defense: one monkey with a hammer walks up the lane and smashes every defense. Shots that miss him hit the forest.
Unity 6000.7.1f1, URP, Input System. Ships as a WebGL build on GitHub Pages: https://nfb1799.github.io/monkey-with-a-hammer/

The full spec is `SPEC.md` on Nik's Desktop, outside this repo. Work one milestone at a time and stop at its gate.

**Design rule:** where the player dodges must matter. If a feature doesn't make that choice more interesting, leave it out.

## Look
1. Chunky toy shapes with fat edges and plain flat colors, like a wooden playset.
2. A warm, saturated forest against flat concrete-gray civilization.
3. Hazard orange means "this can hurt you" and appears on nothing else.

First draft; it gets locked in M2.

| Use | Color |
|---|---|
| Forest floor | `#5E8C3A` |
| Leaves, dark / light | `#3F9B45` / `#8CC63F` |
| Bark | `#7A4A2B` |
| Lane dirt | `#C99A5B` |
| Monkey | `#9C5A2E` |
| Background, highlights | `#FFE9C2` |
| Concrete, light / dark | `#A9ADB0` / `#5F6569` |
| Hazard (threats only) | `#FF6A13` with `#23211F` |

## Layout (`Assets/Game`)
- `Core/`: plain C# without UnityEngine. `ForestSim` holds the tree rules.
- `Runtime/`: `Flow/` (Game, Level, Hud, camera, saves), `Player/`, `Towers/` (towers and projectiles), `Forest/`, `Data/` (ScriptableObject types), `GameEvents`, `Damage`.
- `Data/`: the tuning assets. Change numbers here.
- `Scenes/Bootstrap.unity`: the persistent scene with camera, sun, HUD and `Game`, which loads the level scene on top and reloads it on restart. Play always starts here.
- `Scenes/Graybox.unity`: the M1 level. It is edited by hand; nothing regenerates it. The walkable areas are `Bounds` on the Level object.
- `Tests/`: `EditMode` for the forest rules, `PlayMode` for bots that play the real level.
- `Assets/WebGLTemplates/Game`: the web page. `Assets/Settings`: the render pipeline, with one quality level, "Game".

## Forest rules and tuning
- **Cover:** turrets only aim at the monkey when no standing tree is in the way (or within 3.5 m). Mortars don't need to see him. So the woods hide him but cost trees, and the lane is the other way round. A light green ring means no turret can see him.
- **Dominoes:** a felled tree falls the way it was hit and takes down the trees it lands on. Trees at stake turn yellow while a tower aims or a shell is in the air.
- The run is lost below 50% forest.
- One nail fells one tree. At the spec's 1 damage, misses spread over many trees and none fell.
- Some dodge directions must be clean and others costly. That is why nails fly just past their range and trees stand in groves with gaps.
- First M1 test (2026-12-28): failed all three gate questions. Lost trees only changed the final score, and going straight for each tower was the best route. Cover, dominoes and the 50% limit are the answer to that.
- The PlayMode test logs `BOT careless` and `BOT careful` runs. They catch broken rules, but a gap between them does not mean a person will care: the failed version had one too.

## Architecture rules
- Tuning numbers live in ScriptableObjects, never in MonoBehaviours.
- The forest simulation is plain C# with a seeded random source, and has Edit Mode tests.
- HUD, audio and effects listen to events and never change game state.
- Keep web-only code isolated, so another platform stays possible.
- One shadow-casting light. GPU instancing for trees.

## Build and publish
1. In the editor: Game > Build Web (quick). With the editor closed: `sh Tools/unity.sh web`.
2. `sh Tools/publish-web.sh` replaces the `gh-pages` branch with the new build. That branch keeps no history.

- The release build is smaller but much slower to make. Use it for M5.
- Pages can't send `Content-Encoding`, so Decompression Fallback stays on.
- Build output stays out of `main`. `gh-pages` must not use Git LFS, because Pages doesn't serve LFS files.

## Tests
With the editor closed: `sh Tools/unity.sh test EditMode` and `sh Tools/unity.sh test PlayMode` (about 20 s each). Both can't run at once, because Unity locks the project.

## Git
Plain sentences, no AI attribution.
