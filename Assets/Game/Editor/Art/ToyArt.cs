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
            Flamethrower();
            Generator();
            Hq();
            Props();
            Workers();
            Wreckage();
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

        static readonly Color CreamDark = ToyMesh.Hex("#E8C88F"), Steel = ToyMesh.Hex("#8E9498"), Skin = ToyMesh.Hex("#E8A873"), Red = ToyMesh.Hex("#B8402F");

        // The base all civilization's machines share: a poured octagon with a striped collar if it's dangerous.
        static void Plinth(ToyMesh m, float radius, bool striped)
        {
            m.Move(0, 0, 0);
            m.Turn(8, Concrete, (0, 0, 0), (radius, 0, 0.06f), (radius - 0.06f, 0.24f, 0.08f), (0, 0.24f, 0));
            if (striped) m.Turn(16, s => s % 2 == 0 ? Hazard : Ink, (0, 0.24f, 0), (radius * 0.76f, 0.24f, 0.03f), (radius * 0.76f, 0.46f, 0.03f), (0, 0.46f, 0));
            else m.Turn(16, ConcreteDark, (0, 0.24f, 0), (radius * 0.76f, 0.24f, 0.03f), (radius * 0.76f, 0.46f, 0.03f), (0, 0.46f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * (0.25f + 0.5f * i);
                m.Move(Mathf.Cos(a) * radius * 0.85f, 0.24f, Mathf.Sin(a) * radius * 0.85f).Disc(6, ConcreteDark, 0.09f, 0, 0.07f, 0.02f);
            }
            m.Move(0, 0, 0);
        }

        static void Flamethrower()
        {
            var m = new ToyMesh();
            Plinth(m, 1.05f, true);
            m.Disc(12, ConcreteDark, 0.42f, 0.46f, 0.3f, 0.05f);
            m.Save("FlamethrowerBase");

            // Pivot 0.95 m up. Two fat gas bottles, one gauge and a trumpet of a nozzle.
            var h = new ToyMesh();
            h.Move(0, 0.05f, -0.05f).Box(Concrete, new Vector3(0.7f, 0.5f, 1.1f), 0.14f);
            foreach (int side in new[] { -1, 1 })
            {
                h.Move(side * 0.36f, 0.5f, -0.75f, Forward).Turn(16, Hazard, (0, 0, 0), (0.33f, 0, 0.16f), (0.33f, 1.15f, 0.2f), (0, 1.15f, 0));
                h.Move(side * 0.36f, 0.5f, -0.42f, Forward).Disc(16, Ink, 0.345f, 0, 0.12f, 0.02f);
                h.Move(side * 0.36f, 0.5f, 0.42f, Forward).Disc(8, Steel, 0.1f, -0.05f, 0.18f, 0.03f);
            }
            h.Move(0, 0.92f, 0.02f, Quaternion.Euler(55, 0, 0)).Disc(16, Steel, 0.24f, -0.06f, 0.12f, 0.03f).Disc(16, Cream, 0.18f, 0.04f, 0.04f, 0.01f);
            h.Slab(Ink, new Vector3(0.03f, 0.09f, 0.05f), new Vector3(0.05f, 0.02f, 0.18f));
            h.Move(0, 0.02f, 0.4f, Forward).Turn(16, Ink, (0, 0, 0), (0.17f, 0, 0), (0.15f, 0.45f, 0.04f), (0.36f, 0.85f, 0.05f), (0.28f, 0.86f, 0.02f), (0.1f, 0.6f, 0));
            h.Move(0, 0.02f, 0.62f, Forward).Disc(16, Steel, 0.21f, 0, 0.1f, 0.03f);
            h.Save("FlamethrowerHead");
        }

        // Harmless, so no orange on it.
        static void Generator()
        {
            var m = new ToyMesh();
            Plinth(m, 1.1f, false);
            m.Disc(20, Steel, 0.62f, 0.46f, 0.95f, 0.1f);
            for (int i = 0; i < 3; i++) m.Disc(20, Cream, 0.76f, 0.55f + 0.29f * i, 0.17f, 0.07f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Move(side * 0.86f, 0.24f, 0).Box(ConcreteDark, new Vector3(0.3f, 1.5f, 0.5f), 0.08f);
                m.Move(side * 0.86f, 1.0f, 0).Ball(10, Cream, 0.17f);
            }
            m.Move(0, 1.41f, 0).Disc(12, Ink, 0.2f, 0, 0.16f, 0.04f);
            m.Save("GeneratorBody");

            var f = new ToyMesh();
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, 90 * i, 0);
                f.Move((turn * Vector3.forward * 0.42f).x, 0, (turn * Vector3.forward * 0.42f).z, turn * Quaternion.Euler(0, 0, 22)).Box(i % 2 == 0 ? Cream : Steel, new Vector3(0.34f, 0.07f, 0.62f), 0.03f);
            }
            f.Move(0, 0, 0).Disc(12, Ink, 0.16f, -0.08f, 0.2f, 0.06f);
            f.Save("GeneratorFan");
        }

        static void Hq()
        {
            var m = new ToyMesh();
            m.Move(0, 0.12f, 0).Box(ConcreteDark, new Vector3(4.2f, 0.24f, 3.6f), 0.08f);
            void Storey(float bottom, Vector3 size, int windows)
            {
                m.Move(0, bottom + size.y / 2, 0).Box(Concrete, size, 0.12f);
                m.Move(0, bottom + size.y, 0).Box(ConcreteDark, new Vector3(size.x + 0.16f, 0.16f, size.z + 0.16f), 0.06f);
                float y = bottom + size.y * 0.52f;
                for (int i = 0; i < windows; i++)
                {
                    float at = (i + 0.5f) / windows - 0.5f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (bottom > 0.5f || side > 0 || Mathf.Abs(at) > 0.2f)
                            m.Move(at * size.x * 0.92f, y, side * size.z / 2).Box(Cream, new Vector3(size.x * 0.6f / windows, size.y * 0.42f, 0.1f), 0.04f);
                        m.Move(side * size.x / 2, y, at * size.z * 0.92f).Box(Cream, new Vector3(0.1f, size.y * 0.42f, size.z * 0.6f / windows), 0.04f);
                    }
                }
            }
            Storey(0.24f, new Vector3(3.6f, 1.25f, 3f), 5);
            Storey(1.5f, new Vector3(2.9f, 1.05f, 2.4f), 4);
            Storey(2.55f, new Vector3(2.2f, 0.85f, 1.8f), 3);
            // Revolving door, awning and doormat.
            m.Move(0, 0.75f, -1.5f).Box(Ink, new Vector3(0.95f, 1.05f, 0.14f), 0.05f);
            m.Move(0, 1.36f, -1.78f, Quaternion.Euler(-12, 0, 0)).Box(Red, new Vector3(1.3f, 0.1f, 0.65f), 0.04f);
            m.Move(0, 0.26f, -1.72f).Box(Red, new Vector3(0.8f, 0.06f, 0.3f), 0.02f);
            // The name stands on the first roof.
            m.Move(0, 1.98f, -1.42f).Text("HQ", Red, 0.72f, 0.2f);
            // The part that fights back.
            m.Move(0.35f, 3.4f, 0).Turn(12, s => s % 2 == 0 ? Hazard : Ink, (0, 0, 0), (0.62f, 0, 0.03f), (0.62f, 0.2f, 0.03f), (0, 0.2f, 0));
            m.Move(0.35f, 3.6f, 0).Turn(16, Hazard, (0, 0, 0), (0.56f, 0, 0.05f), (0.5f, 0.6f, 0.1f), (0, 0.6f, 0));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * i / 3f;
                m.Move(0.35f + Mathf.Cos(a) * 0.3f, 4.12f, Mathf.Sin(a) * 0.3f).Disc(8, Ink, 0.12f, 0, 0.16f, 0.03f);
            }
            m.Move(-0.7f, 3.4f, 0.3f).Disc(8, Steel, 0.06f, 0, 0.6f, 0.02f);
            m.Move(-0.7f, 4.0f, 0.3f, Quaternion.Euler(-50, 30, 0)).Turn(14, Steel, (0, 0, 0), (0.12f, 0, 0), (0.42f, 0.2f, 0.03f), (0.36f, 0.22f, 0), (0, 0.06f, 0));
            m.Save("HqBody");
        }

        static void Props()
        {
            var sign = new ToyMesh();
            foreach (int side in new[] { -1, 1 }) sign.Move(side * 0.9f, 0.7f, 0.08f).Box(Steel, new Vector3(0.12f, 1.4f, 0.12f), 0.03f);
            sign.Move(0, 1.35f, 0).Box(Cream, new Vector3(2.7f, 1.15f, 0.14f), 0.05f);
            sign.Move(0, 1.6f, -0.09f).Text("COMING", Red, 0.34f, 0.06f);
            sign.Move(0, 1.13f, -0.09f).Text("SOON", Red, 0.34f, 0.06f);
            sign.Save("Sign");

            var meter = new ToyMesh();
            meter.Move(0, 0, 0).Disc(8, ConcreteDark, 0.26f, 0, 0.1f, 0.03f).Disc(8, Steel, 0.07f, 0.1f, 1.05f, 0.01f);
            meter.Move(0, 1.28f, 0).Box(Steel, new Vector3(0.38f, 0.42f, 0.26f), 0.08f);
            meter.Move(0, 1.47f, 0, Sideways).Disc(14, Steel, 0.19f, -0.13f, 0.26f, 0.05f);
            meter.Move(0, 1.42f, -0.13f).Box(Cream, new Vector3(0.26f, 0.16f, 0.05f), 0.02f);
            meter.Move(0, 1.2f, -0.14f).Box(Ink, new Vector3(0.05f, 0.12f, 0.03f), 0.01f);
            meter.Save("Meter");

            var kiosk = new ToyMesh();
            kiosk.Move(0, 0.5f, 0).Box(Concrete, new Vector3(2.2f, 1f, 1.7f), 0.1f);
            kiosk.Move(0, 1.05f, -0.1f).Box(Wood, new Vector3(2.4f, 0.12f, 2f), 0.05f);
            foreach (int side in new[] { -1, 1 })
                foreach (float z in new[] { -0.75f, 0.75f }) kiosk.Move(side * 1f, 1.6f, z).Box(Steel, new Vector3(0.1f, 1.1f, 0.1f), 0.02f);
            for (int i = 0; i < 6; i++) kiosk.Move(-1.05f + 0.42f * i, 2.2f, -0.1f, Quaternion.Euler(-9, 0, 0)).Box(i % 2 == 0 ? Red : Cream, new Vector3(0.42f, 0.14f, 2.2f), 0.05f);
            kiosk.Move(0, 0.55f, -0.88f).Text("COFFEE", Red, 0.34f, 0.06f);
            kiosk.Move(0, 2.3f, 0).Turn(14, Cream, (0, 0, 0), (0.3f, 0, 0.05f), (0.42f, 0.7f, 0.04f), (0, 0.7f, 0)).Turn(14, Bark, (0, 0.2f, 0), (0.37f, 0.2f, 0.02f), (0.41f, 0.46f, 0.02f), (0, 0.46f, 0));
            kiosk.Move(0, 2.98f, 0).Disc(14, Red, 0.46f, 0, 0.1f, 0.03f);
            kiosk.Save("Kiosk");

            var pad = new ToyMesh();
            pad.Turn(8, CreamDark, (0, 0, 0), (1.75f, 0, 0), (1.7f, 0.05f, 0.02f), (0, 0.05f, 0));
            pad.Save("Pad");
        }

        // His middle is the origin; he is 1.1 m tall.
        static void Workers()
        {
            var b = new ToyMesh();
            b.Move(0, 0, 0).Turn(12, ConcreteDark, (0, -0.25f, 0), (0.2f, -0.25f, 0.05f), (0.22f, 0.1f, 0.08f), (0.12f, 0.2f, 0.04f), (0, 0.2f, 0));
            b.Move(0, 0.34f, 0).Ball(14, Skin, 0.2f);
            b.Move(-0.07f, 0.36f, 0.18f).Ball(6, Ink, 0.028f);
            b.Move(0.07f, 0.36f, 0.18f).Ball(6, Ink, 0.028f);
            b.Move(0, 0.29f, 0.19f, Quaternion.identity, new Vector3(1.6f, 0.7f, 0.8f)).Ball(8, Bark, 0.055f);
            b.Move(0, 0.42f, 0).Turn(14, Cream, (0, 0, 0), (0.27f, 0, 0.02f), (0.27f, 0.04f, 0.01f), (0.21f, 0.05f, 0.02f), (0.17f, 0.2f, 0.09f), (0, 0.2f, 0));
            b.Move(0, 0.02f, 0.2f).Box(Red, new Vector3(0.07f, 0.24f, 0.05f), 0.02f);
            b.Save("WorkerBody");
            var limb = new ToyMesh();
            limb.Turn(8, ConcreteDark, (0, -0.28f, 0), (0.065f, -0.28f, 0.02f), (0.065f, 0.02f, 0.03f), (0, 0.02f, 0));
            limb.Move(0, -0.3f, 0.01f).Ball(8, Skin, 0.075f);
            limb.Save("WorkerArm");
            var leg = new ToyMesh();
            leg.Turn(8, Ink, (0, -0.26f, 0), (0.075f, -0.26f, 0.02f), (0.075f, 0.02f, 0.03f), (0, 0.02f, 0));
            leg.Move(0, -0.27f, 0.04f).Box(Bark, new Vector3(0.14f, 0.08f, 0.24f), 0.03f);
            leg.Save("WorkerLeg");
        }

        // What flies off, and what stays behind.
        static void Wreckage()
        {
            var drum = new ToyMesh();
            drum.Turn(14, Ink, (0, -0.13f, 0), (0.36f, -0.13f, 0.03f), (0.36f, 0.13f, 0.06f), (0, 0.13f, 0));
            drum.Save("PartDrum");
            var barrel = new ToyMesh();
            barrel.Move(0, 0, -0.35f, Forward).Turn(12, Ink, (0, 0, 0), (0.15f, 0, 0), (0.15f, 0.5f, 0.02f), (0.21f, 0.52f, 0.03f), (0.21f, 0.72f, 0.05f), (0, 0.72f, 0));
            barrel.Save("PartBarrel");
            var lens = new ToyMesh();
            lens.Disc(14, Concrete, 0.25f, -0.06f, 0.12f, 0.04f).Disc(14, Cream, 0.19f, 0.04f, 0.05f, 0.02f).Disc(10, Ink, 0.09f, 0.08f, 0.03f, 0.01f);
            lens.Save("PartLens");
            var bottle = new ToyMesh();
            bottle.Turn(16, Hazard, (0, -0.55f, 0), (0.33f, -0.55f, 0.16f), (0.33f, 0.55f, 0.2f), (0, 0.55f, 0)).Disc(16, Ink, 0.345f, -0.25f, 0.12f, 0.02f);
            bottle.Save("PartBottle");
            var plate = new ToyMesh();
            plate.Box(Concrete, new Vector3(0.6f, 0.16f, 0.45f), 0.05f);
            plate.Save("PartPlate");
            var shard = new ToyMesh();
            shard.Box(Hazard, new Vector3(0.5f, 0.1f, 0.36f), 0.04f);
            shard.Save("PartShard");
            var ring = new ToyMesh();
            ring.Disc(16, Cream, 0.5f, -0.08f, 0.16f, 0.07f);
            ring.Save("PartRing");
            var window = new ToyMesh();
            window.Box(Cream, new Vector3(0.5f, 0.5f, 0.1f), 0.04f);
            window.Save("PartWindow");
            var letter = new ToyMesh();
            letter.Text("O", Red, 0.6f, 0.14f);
            letter.Save("PartLetter");
            var stripe = new ToyMesh();
            stripe.Box(Red, new Vector3(0.4f, 0.12f, 1.1f), 0.05f);
            stripe.Save("PartAwning");

            void Pile(string name, float size)
            {
                var random = new System.Random(5);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                var p = new ToyMesh();
                p.Turn(8, Concrete, (0, 0, 0), (0.95f * size, 0, 0.06f), (0.88f * size, 0.2f, 0.08f), (0, 0.12f, 0));
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f, d = R(0.15f, 0.65f) * size;
                    p.Move(Mathf.Cos(a) * d, 0.22f, Mathf.Sin(a) * d, Quaternion.Euler(R(-30, 30), R(0, 360), R(-30, 30)))
                        .Box(i % 3 == 0 ? Concrete : i % 3 == 1 ? ConcreteDark : Ink, new Vector3(R(0.3f, 0.6f), R(0.12f, 0.25f), R(0.2f, 0.45f)) * Mathf.Sqrt(size), 0.04f);
                }
                p.Save(name);
            }
            Pile("Rubble", 1f);
            Pile("RubbleBig", 2.1f);

            var shell = new ToyMesh();
            shell.Ball(16, Ink, 0.36f).Disc(16, Hazard, 0.375f, -0.07f, 0.14f, 0.03f);
            shell.Save("Shell");
            var arrow = new ToyMesh();
            arrow.Slab(Cream, new Vector3(0, 0, -0.1f), new Vector3(0.16f, 0.06f, 0.4f));
            foreach (int side in new[] { -1, 1 })
                arrow.Move(side * 0.13f, 0, 0.13f, Quaternion.Euler(0, side * -45f, 0)).Slab(Cream, Vector3.zero, new Vector3(0.16f, 0.06f, 0.5f));
            arrow.Save("Pointer");
            var white = ToyMesh.Hex("#FFFFFF");
            new ToyMesh().Box(white, new Vector3(1f, 0.35f, 0.6f), 0.1f).Save("FxChip");
            new ToyMesh().Ball(10, white, 0.5f).Save("FxPuff");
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
