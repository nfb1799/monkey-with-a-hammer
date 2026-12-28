using UnityEditor;
using UnityEngine;

namespace MonkeyHammer.EditorTools
{
    /// <summary>The shapes in final style. Change one here and run Game > Rebuild Toy Meshes; prefabs pick it up.</summary>
    public static class ToyArt
    {
        // The palette from CLAUDE.md. The number is the wood grain: nature and the monkey are wood, civilization is smooth.
        static readonly Color
            LeafDark = ToyMesh.Hex("#2F8A4C", 0.35f), Leaf = ToyMesh.Hex("#45A348", 0.35f), LeafLight = ToyMesh.Hex("#7DBB3C", 0.35f),
            Bark = ToyMesh.Hex("#7A4A2B", 0.8f), Wood = ToyMesh.Hex("#E3B276", 1f), Monkey = ToyMesh.Hex("#9C5A2E", 0.6f), Cream = ToyMesh.Hex("#FFE9C2"),
            Blue = ToyMesh.Hex("#2C6FB7"), Ink = ToyMesh.Hex("#23211F"), Hazard = ToyMesh.Hex("#FF6A13"),
            Concrete = ToyMesh.Hex("#B4B8BB"), ConcreteDark = ToyMesh.Hex("#5F6569");

        static readonly Quaternion Forward = Quaternion.Euler(90, 0, 0), Sideways = Quaternion.Euler(0, 0, 90);

        [MenuItem("Game/Rebuild Toy Meshes")]
        public static void Build()
        {
            Trees();
            NailTurret();
            MonkeyParts();
            Effects();
            AssetDatabase.SaveAssets();
        }

        static ToyMesh Peg(float top)
        {
            var m = new ToyMesh();
            m.Turn(12, Bark, (0, 0, 0), (0.36f, 0, 0.05f), (0.25f, 0.3f, 0.12f), (0.2f, top, 0.04f), (0, top, 0));
            return m;
        }

        static void Trees()
        {
            // Stacking-ring toys: rings on a peg with a bare wooden knob.
            var a = Peg(2.9f);
            a.Disc(28, LeafDark, 0.98f, 0.95f, 0.56f, 0.24f).Disc(28, Leaf, 0.78f, 1.57f, 0.52f, 0.23f).Disc(28, LeafDark, 0.55f, 2.15f, 0.48f, 0.21f);
            a.Move(0, 2.86f, 0).Ball(12, Wood, 0.23f);
            a.Save("TreeStack");

            var b = Peg(2.85f);
            float y = 0.9f;
            for (int i = 0; i < 4; i++)
            {
                b.Disc(18, i % 2 == 0 ? Leaf : LeafLight, 0.88f - 0.18f * i, y, 0.42f, 0.19f);
                y += 0.48f;
            }
            b.Move(0, 2.88f, 0).Ball(12, Wood, 0.21f);
            b.Save("TreeSpire");

            var c = Peg(2.6f);
            c.Disc(28, Leaf, 0.95f, 0.95f, 0.78f, 0.36f).Disc(28, LeafDark, 0.72f, 1.8f, 0.7f, 0.33f);
            c.Move(0, 2.66f, 0).Ball(12, Wood, 0.24f);
            c.Save("TreeBun");

            var d = Peg(2.4f);
            d.Disc(28, LeafDark, 0.72f, 0.95f, 0.36f, 0.17f);
            d.Move(0, 2.08f, 0).Ball(28, LeafLight, 0.84f);
            d.Move(0, 2.98f, 0).Ball(12, Wood, 0.2f);
            d.Save("TreeBall");

            var s = new ToyMesh();
            s.Turn(14, Bark, (0, 0, 0), (0.38f, 0, 0.05f), (0.3f, 0.26f, 0), (0, 0.26f, 0));
            s.Disc(14, Wood, 0.27f, 0.24f, 0.05f, 0.02f);
            s.Save("Stump");
        }

        static void NailTurret()
        {
            var m = new ToyMesh();
            m.Turn(8, Concrete, (0, 0, 0), (0.92f, 0, 0.06f), (0.86f, 0.24f, 0.08f), (0, 0.24f, 0));
            m.Turn(16, s => s % 2 == 0 ? Hazard : Ink, (0, 0.24f, 0), (0.68f, 0.24f, 0.03f), (0.68f, 0.5f, 0.03f), (0, 0.5f, 0));
            m.Turn(8, Concrete, (0, 0.5f, 0), (0.74f, 0.5f, 0.05f), (0.6f, 0.66f, 0.06f), (0, 0.66f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * (0.25f + 0.5f * i);
                m.Move(Mathf.Cos(a) * 0.74f, 0.24f, Mathf.Sin(a) * 0.74f).Disc(6, ConcreteDark, 0.09f, 0, 0.07f, 0.02f);
            }
            m.Save("TurretBase");

            // Its pivot is 1 m up. One big lens for an eye, so you can always tell where it looks.
            var h = new ToyMesh();
            h.Move(0, -0.28f, 0).Disc(12, ConcreteDark, 0.36f, -0.08f, 0.16f, 0.04f);
            h.Move(0, 0.12f, -0.05f).Box(Hazard, new Vector3(0.92f, 0.72f, 1f), 0.16f);
            h.Move(0, 0.5f, -0.2f).Turn(14, Ink, (0, 0, 0), (0.36f, 0, 0.03f), (0.36f, 0.26f, 0.06f), (0, 0.26f, 0));
            for (int i = 0; i < 7; i++)
            {
                float a = 2 * Mathf.PI * i / 7;
                h.Move(Mathf.Cos(a) * 0.25f, 0.74f, -0.2f + Mathf.Sin(a) * 0.25f).Disc(8, Concrete, 0.065f, 0, 0.09f, 0.02f);
            }
            h.Move(0, -0.04f, 0.4f, Forward).Turn(12, Ink, (0, 0, 0), (0.15f, 0, 0), (0.15f, 0.5f, 0.02f), (0.21f, 0.52f, 0.03f), (0.21f, 0.72f, 0.05f), (0, 0.72f, 0));
            h.Move(0, 0.26f, 0.42f, Forward).Disc(14, Concrete, 0.25f, 0, 0.12f, 0.04f).Disc(14, Cream, 0.19f, 0.1f, 0.05f, 0.02f).Disc(10, Ink, 0.09f, 0.14f, 0.03f, 0.01f);
            h.Move(-0.5f, 0.12f, -0.05f, Sideways).Disc(10, ConcreteDark, 0.17f, -0.06f, 0.1f, 0.03f);
            h.Move(0.5f, 0.12f, -0.05f, Sideways).Disc(10, ConcreteDark, 0.17f, -0.06f, 0.1f, 0.03f);
            h.Save("TurretHead");

            var n = new ToyMesh();
            n.Move(0, 0, -0.35f, Forward).Turn(8, Hazard, (0, 0, 0), (0.17f, 0, 0.02f), (0.17f, 0.07f, 0.02f), (0.07f, 0.08f, 0), (0.07f, 0.58f, 0), (0, 0.76f, 0));
            n.Save("Nail");
        }

        // The monkey's middle, 0.8 m up, is the origin of all his parts.
        static void MonkeyParts()
        {
            var b = new ToyMesh();
            b.Turn(28, Monkey, (0, -0.5f, 0), (0.34f, -0.5f, 0.1f), (0.44f, -0.12f, 0.2f), (0.27f, 0.3f, 0.12f), (0, 0.3f, 0));
            b.Move(0, -0.15f, 0.24f, Quaternion.identity, new Vector3(0.95f, 1.1f, 0.8f)).Ball(24, Cream, 0.3f);
            // Bandana.
            b.Move(0, 0.2f, 0).Turn(16, Blue, (0, 0, 0), (0.37f, 0, 0.05f), (0.33f, 0.13f, 0.05f), (0, 0.13f, 0));
            b.Move(0.06f, 0.24f, -0.38f, Quaternion.Euler(-25, 0, 18)).Box(Blue, new Vector3(0.15f, 0.07f, 0.3f), 0.03f);
            b.Move(-0.08f, 0.22f, -0.37f, Quaternion.Euler(-10, 0, -24)).Box(Blue, new Vector3(0.14f, 0.07f, 0.26f), 0.03f);
            // A tail of beads.
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, a = Mathf.Lerp(-0.4f, 3.4f, t);
                b.Move(0, -0.18f + 0.26f * (1f - Mathf.Cos(a)) - 0.02f, -0.5f - 0.24f * Mathf.Sin(a) - 0.12f * t).Ball(10, i % 2 == 0 ? Monkey : Wood, 0.1f - 0.02f * t);
            }
            // Head.
            b.Move(0, 0.58f, 0, Quaternion.identity, new Vector3(1.06f, 0.92f, 0.96f)).Ball(28, Monkey, 0.42f);
            b.Move(0, 0.47f, 0.26f, Quaternion.identity, new Vector3(1.15f, 0.8f, 0.8f)).Ball(22, Cream, 0.26f);
            b.Move(-0.13f, 0.66f, 0.27f, Quaternion.identity, new Vector3(1, 1.15f, 0.8f)).Ball(18, Cream, 0.17f);
            b.Move(0.13f, 0.66f, 0.27f, Quaternion.identity, new Vector3(1, 1.15f, 0.8f)).Ball(18, Cream, 0.17f);
            b.Move(-0.12f, 0.67f, 0.4f).Ball(8, Ink, 0.06f);
            b.Move(0.12f, 0.67f, 0.4f).Ball(8, Ink, 0.06f);
            b.Move(0, 0.53f, 0.48f, Quaternion.identity, new Vector3(1.3f, 0.8f, 0.7f)).Ball(8, Ink, 0.05f);
            foreach (int side in new[] { -1, 1 })
            {
                b.Move(side * 0.5f, 0.64f, -0.02f, Forward).Disc(14, Monkey, 0.25f, -0.07f, 0.14f, 0.05f);
                b.Move(side * 0.51f, 0.64f, 0.05f, Forward).Disc(12, Cream, 0.16f, 0, 0.04f, 0.015f);
            }
            b.Move(0, 0.97f, 0.02f, Quaternion.Euler(20, 0, 0)).Turn(8, Monkey, (0, -0.08f, 0), (0.09f, -0.08f, 0), (0.05f, 0.08f, 0.03f), (0, 0.16f, 0));
            b.Save("MonkeyBody");

            // Hangs from the hip.
            var leg = new ToyMesh();
            leg.Turn(10, Monkey, (0, -0.3f, 0), (0.12f, -0.3f, 0), (0.12f, 0.06f, 0.05f), (0, 0.06f, 0));
            leg.Move(0, -0.29f, 0.07f, Quaternion.identity, new Vector3(1, 0.62f, 1.5f)).Ball(18, Cream, 0.17f);
            leg.Save("MonkeyLeg");

            // Reaches out along +z. The head is as big as he is.
            var w = new ToyMesh();
            w.Move(0, 0, 0.3f, Forward).Turn(10, Wood, (0, 0, 0), (0.09f, 0, 0.03f), (0.065f, 0.5f, 0), (0.075f, 1.5f, 0.02f), (0, 1.5f, 0));
            w.Move(0, 0, 0.38f, Forward).Disc(10, Blue, 0.105f, 0, 0.3f, 0.02f);
            w.Move(0, 0, 1.55f).Turn(28, Wood, (0, -0.62f, 0), (0.4f, -0.62f, 0.07f), (0.4f, 0.62f, 0.07f), (0, 0.62f, 0));
            w.Disc(28, Blue, 0.425f, -0.44f, 0.16f, 0.03f).Disc(28, Blue, 0.425f, 0.28f, 0.16f, 0.03f);
            foreach (int side in new[] { -1, 1 })
            {
                w.Move(side * 0.17f, 0.04f, 0.25f, Quaternion.Euler(90, side * -14f, 0)).Disc(10, Monkey, 0.09f, -0.12f, 0.42f, 0.04f);
                w.Move(side * 0.06f, 0.02f, side < 0 ? 0.45f : 0.62f).Ball(10, Cream, 0.13f);
            }
            w.Save("Hammer");
        }

        static void Effects()
        {
            var flame = new ToyMesh();
            void Tongue(float x, float y, float z, float size, Color c) =>
                flame.Move(x, y, z, Quaternion.identity, Vector3.one * size).Turn(10, c, (0, 0, 0), (0.3f, 0.06f, 0.1f), (0.26f, 0.42f, 0.14f), (0, 1.05f, 0));
            Tongue(0, 2.5f, 0, 1.15f, Hazard); Tongue(0.62f, 1.5f, 0.3f, 0.95f, Hazard); Tongue(-0.55f, 1.6f, 0.42f, 0.9f, Hazard);
            Tongue(-0.35f, 1.55f, -0.62f, 1f, Hazard); Tongue(0.45f, 1.9f, -0.4f, 0.8f, Hazard); Tongue(0.12f, 2.1f, 0.5f, 0.75f, Cream);
            flame.Save("TreeFire");
            new ToyMesh().Fan(110f).Save("FlameSweep");
            new ToyMesh().Fan(34f).Save("Flame");
        }

        /// <summary>A plywood board with a painted top. The top is at y = 0.</summary>
        public static Mesh Board(string name, Rect[] areas)
        {
            var m = new ToyMesh();
            var layers = new[] { (ToyMesh.Hex("#6A9A40"), 0.2f), (ToyMesh.Hex("#F0CB94"), 0.26f), (ToyMesh.Hex("#A8713F"), 0.2f), (ToyMesh.Hex("#F0CB94"), 0.26f), (ToyMesh.Hex("#A8713F"), 0.2f) };
            foreach (var r in areas)
            {
                float y = 0f;
                foreach (var (paint, thick) in layers)
                {
                    m.Move(r.center.x, y - thick / 2, r.center.y).Box(paint, new Vector3(r.width, thick, r.height), y == 0f ? 0.1f : 0.03f);
                    y -= thick;
                }
            }
            return m.Save(name);
        }

        /// <summary>The lane: a strip of paint, just proud of the board.</summary>
        public static Mesh Strip(string name, Vector2[] path, float width)
        {
            var m = new ToyMesh();
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i - 1], b = path[i], mid = (a + b) / 2, size = b - a;
                m.Move(mid.x, 0, mid.y).Box(ToyMesh.Hex("#D3A66A"), new Vector3(Mathf.Abs(size.x) + width, 0.06f, Mathf.Abs(size.y) + width), 0.03f);
            }
            return m.Save(name);
        }
    }
}
