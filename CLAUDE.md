# Monkey With a Hammer (working title)

Reverse tower defense: one monkey with a hammer smashes the generators and then the HQ. Shots that miss him hit the forest.
Unity 6000.7.1f1, URP, Input System. Ships as a WebGL build on GitHub Pages: https://nfb1799.github.io/monkey-with-a-hammer/

The full spec is `SPEC.md` on Nik's Desktop, outside this repo. Work one milestone at a time and stop at its gate.

**Design rule:** where the player dodges must matter. If a feature doesn't make that choice more interesting, leave it out.

## Look (locked in M2)
1. Everything is a painted wooden toy on a plywood board: turned shapes, fat rounded edges, plain paint, a little wood grain.
2. The forest and the monkey are warm wood with rich greens. Civilization is smooth, flat concrete gray without grain.
3. Hazard orange means "this can hurt you" and appears on nothing else. Yellow means "this tree is at stake".

The finished sample is the monkey, the nail turret and the trees. Everything else is still plain blocks in the same palette, until M3.

| Use | Color |
|---|---|
| Board | `#6A9A40`, plywood edge `#F0CB94` / `#A8713F` |
| Leaves, dark / mid / light | `#2F8A4C` / `#45A348` / `#7DBB3C` |
| Bark, bare wood | `#7A4A2B`, `#E3B276` |
| Lane | `#D3A66A` |
| Monkey, bandana | `#9C5A2E`, `#2C6FB7` |
| Background, highlights | `#FFE9C2` |
| Tree at stake | `#FFD21F` |
| Concrete, light / dark | `#B4B8BB` / `#5F6569` |
| Hazard (threats only) | `#FF6A13` with `#23211F` |

- Shapes are made in code: `Editor/Art/ToyArt.cs`, built from the tools in `ToyMesh.cs`. Change one there, then Game > Rebuild Toy Meshes. The paint is in the vertex colors, and their alpha is the wood grain.
- One shader, `Art/Toy.shader`, for everything solid. Its tint makes the threatened, burning, regrown and see-through trees.

## Layout (`Assets/Game`)
- `Core/`: plain C# without UnityEngine. `ForestSim` holds the tree and fire rules, `HqShield` the shield.
- `Runtime/`: `Flow/` (Game, Level, Hud, camera, saves), `Player/`, `Towers/` (everything that can be smashed, and projectiles), `Forest/`, `Data/` (ScriptableObject types), `GameEvents`, `Damage`.
- `Data/`: the tuning assets. Change numbers here.
- `Scenes/Bootstrap.unity`: the persistent scene with camera, sun, HUD and `Game`, which loads the level scene on top and reloads it on restart. Play always starts here.
- `Art/`: the toy shader and meshes.
- `Scenes/Toolkit.unity`: the M2 level, with every defense. It is edited by hand; nothing regenerates it. The walkable areas are `Bounds` on the Level object.
- `Tests/`: `EditMode` for the forest rules, `PlayMode` for bots that play the real level.
- `Assets/WebGLTemplates/Game`: the web page. `Assets/Settings`: the render pipeline, with one quality level, "Game".

## Defenses
`Structure` is anything that can be smashed. `Tower` adds the wait, wind up, attack, rest loop. Every attack has a visible windup.

| Defense | What the player should do about it |
|---|---|
| Nail turret | Break its line of sight, or dodge away from trees |
| Mortar | Keep moving, stay away from groves, or bat the shell |
| Flamethrower | It aims once and then sweeps. Come from a side without trees, get out of the fan, hit while it rests |
| Logging mech | Fells trees from the start. Go for it early, step out of its circle |
| Repair drone | Rebuilds a smashed tower in 12 s. Knock it down while it hovers there |
| Generator | Passive. All must go before the HQ can be hurt |
| HQ | One volley around the monkey at half health |

- The run is won when the HQ falls. Towers can be left standing.
- The mech fells a tree every 5 s, not the spec's 4 s. At 4 s slow play lost the forest to it alone.

## Forest rules and tuning
- **Cover:** turrets only aim at the monkey when no standing tree is in the way (or within 3.5 m). Mortars don't need to see him. So the woods hide him but cost trees, and the lane is the other way round. A light green ring means no turret can see him.
- **Dominoes:** a felled tree falls the way it was hit and takes down the trees it lands on. Trees at stake turn yellow while a tower aims or a shell is in the air.
- **Fire:** a burning tree is gone after 5 s and may ignite its neighbors. A swing puts it out. It still counts and still gives cover while it burns.
- The run is lost below 50% forest.
- Each structure regrows trees only once, so a rebuilt tower can't be farmed.
- One nail fells one tree. At the spec's 1 damage, misses spread over many trees and none fell.
- Some dodge directions must be clean and others costly. That is why nails fly just past their range and trees stand in groves with gaps.
- First M1 test (2026-12-28): failed all three gate questions. Lost trees only changed the final score, and going straight for each tower was the best route. Cover, dominoes and the 50% limit are the answer to that. The second test passed.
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
