using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MonkeyHammer.Tests
{
    /// <summary>Plays the real level through the normal controls, faster than real time.</summary>
    public class BotRunTests
    {
        sealed class NoSaves : ISaveStore
        {
            public float? BestForest(string levelId) => null;
            public void SaveBestForest(string levelId, float percent) { }
            public bool SoundOn { get; set; } = true;
        }

        /// <summary>
        /// Walks at the nearest generator, then the HQ, and hits whatever it meets on the way. The careless one weaves without a thought for the trees.
        /// The careful one is otherwise the same, but dodges to where a miss does the least harm.
        /// The gap in forest % between them shows how much the dodge direction matters.
        /// </summary>
        sealed class Bot : IPlayerControls
        {
            readonly Level level;
            readonly bool careful;
            readonly float phase;
            float nextSwing, nextRoll, nextThink;
            Vector3 dodge;

            public Bot(Level level, bool careful, float phase)
            {
                this.level = level;
                this.careful = careful;
                this.phase = phase;
            }

            public PlayerInputs Read(Vector3 me)
            {
                float Far(Structure s) => Flat.Distance(s.transform.position, me);
                var target = level.Structures.Where(s => !s.Smashed && Far(s) < 5f && !(s is Hq && level.Hq.Shielded)).OrderBy(Far).FirstOrDefault();
                if (!target) target = level.Generators.Where(g => !g.Smashed).OrderBy(Far).FirstOrDefault();
                if (!target) target = level.Hq;
                var to = Flat.Direction(me, level.WayTo(me, target.transform.position), Vector3.forward);
                float distance = Flat.Distance(me, target.transform.position);
                float reach = target is Hq ? 2.8f : 1.9f;
                var side = Vector3.Cross(Vector3.up, to);
                if (Time.time >= nextThink)
                {
                    nextThink = Time.time + 0.3f;
                    float weave = Mathf.Repeat(Time.time + phase, 2.4f) < 1.2f ? 1f : -1f;
                    if (careful)
                    {
                        float left = Harm(me + (to - side * 1.2f).normalized * 2.5f), right = Harm(me + (to + side * 1.2f).normalized * 2.5f);
                        if (Mathf.Abs(left - right) > 0.5f) weave = right < left ? 1f : -1f;
                    }
                    dodge = side * weave;
                }
                var inputs = new PlayerInputs { Aim = to, Move = distance > reach ? (to + dodge * (distance > 3f ? 1.2f : 0f)).normalized : Vector3.zero };
                if (distance < reach + 0.7f && Time.time >= nextSwing) { inputs.SwingPressed = inputs.SwingHeld = true; nextSwing = Time.time + 0.4f; }
                if (distance > 3.5f && distance < 10f && Time.time >= nextRoll) { inputs.RollPressed = true; nextRoll = Time.time + 1.1f; }
                return inputs;
            }

            /// <summary>Trees that would be hit by misses if the towers fired at this spot.</summary>
            float Harm(Vector3 spot)
            {
                float harm = 0f;
                foreach (var tower in level.Structures.OfType<Tower>())
                {
                    float range = Flat.Distance(tower.transform.position, spot);
                    if (tower.Smashed || range > tower.Def.range) continue;
                    if (tower is Flamethrower) continue;
                    if (tower is Mortar) { harm += 0.5f * level.Forest.CountBlast(spot, tower.Def.attack.blastRadius); continue; }
                    var line = Flat.Direction(tower.transform.position, spot, Vector3.forward);
                    var from = tower.transform.position + Vector3.up;
                    if (range > tower.Def.alwaysSeesWithin && Physics.SphereCast(from, 0.6f, line, out _, range, Layers.TreeMask)) continue;
                    if (Physics.SphereCast(from, 0.15f, line, out var hit, tower.Def.attack.maxDistance, Layers.TreeMask))
                        harm += level.Forest.CountChain(hit.collider.GetComponent<TreeView>().Index, line);
                }
                return harm;
            }
        }

        const int BotHealth = 60;

        [UnityTest, Timeout(90000)]
        public IEnumerator BotPlaysTheLevelAndRestarts()
        {
            Time.captureFramerate = 60;
            try
            {
                yield return SceneManager.LoadSceneAsync("Bootstrap");
                var game = Object.FindFirstObjectByType<Game>();
                game.Saves = new NoSaves();
                game.PauseWithoutFocus = false;
                while (!Level.Current) yield return null;
                yield return null;
                Assert.IsFalse(Level.Current.Running, "the title screen waits");
                game.Play(false);
                Assert.IsTrue(Level.Current.Running);
                var log = new StringBuilder();
                LevelResult? result = null;
                int runsWon = 0, runsWithTreeLoss = 0;
                GameEvents.LevelEnded += r => result = r;

                for (int run = 1; run <= 6; run++)
                {
                    var level = Level.Current;
                    Assert.AreEqual(100f, level.Forest.Percent, "every run starts with the whole forest");
                    Assert.AreEqual(level.Player.Def.health, level.Player.Health);
                    Assert.IsTrue(level.Hq.Shielded);
                    Assert.IsTrue(level.Structures.All(s => !s.Smashed));
                    result = null;
                    // Enough health to finish, so the forest numbers of different runs can be compared.
                    typeof(Player).GetProperty("Health").SetValue(level.Player, BotHealth);
                    level.Player.Controls = new Bot(level, run % 2 == 0, run / 2 * 0.7f);
                    if (run == 1) { yield return null; yield return null; Picture("start"); }
                    float start = Time.time;
                    int hp = level.Player.Health, left = Left(level), shot = 0;
                    while (result == null && Time.time - start < 200f)
                    {
                        yield return null;
                        if (run == 1 && shot < 6 && Time.time - start > 2.2f * (shot + 1)) Picture("run" + ++shot);
                        if (level.Player.Health == hp && Left(level) == left) continue;
                        hp = level.Player.Health; left = Left(level);
                        log.Append($" {Time.time - start:0}s:hp{hp},t{left},f{level.Forest.Percent:0}");
                    }
                    if (result != null && result.Value.Won) runsWon++;
                    if (level.Forest.Percent < 100f) runsWithTreeLoss++;
                    Debug.Log($"BOT {(run % 2 == 0 ? "careful" : "careless")}: {(result == null ? "out of time" : result.Value.Won ? "won" : result.Value.Reason)} at {Time.time - start:0}s, forest {level.Forest.Percent:0.0}, damage taken {BotHealth - level.Player.Health}{log}");
                    log.Clear();

                    float before = Time.realtimeSinceStartup;
                    game.Restart();
                    while (Level.Current == level || !Level.Current || !Level.Current.Running) yield return null;
                    Assert.Less(Time.realtimeSinceStartup - before, 2f, "restart has to stay under 2 seconds");
                }
                Assert.Greater(runsWon, 0, "the HQ can be reached and smashed");
                Assert.Greater(runsWithTreeLoss, 0, "misses hurt the forest");
            }
            finally { Time.captureFramerate = 0; }
        }

        static int Left(Level level) => level.Structures.Count(s => !s.Smashed);

        static void Picture(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camera = Camera.main;
            var rt = new RenderTexture(1280, 720, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes($"Screenshots/bot-{name}.png", picture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(picture);
        }
    }
}
