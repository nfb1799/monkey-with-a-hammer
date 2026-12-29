using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MonkeyHammer.EditorTools
{
    /// <summary>
    /// Builds chunky toy shapes with rounded, slightly worn edges. Paint goes in the vertex colors; alpha is the wood grain.
    /// </summary>
    public sealed class ToyMesh
    {
        const float Wear = 0.22f;

        readonly List<Vector3> positions = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        /// <summary>Where the next shape goes.</summary>
        public Matrix4x4 At = Matrix4x4.identity;

        public ToyMesh Move(float x, float y, float z) => Move(x, y, z, Quaternion.identity);
        public ToyMesh Move(float x, float y, float z, Quaternion turn) { At = Matrix4x4.TRS(new Vector3(x, y, z), turn, Vector3.one); return this; }
        public ToyMesh Move(float x, float y, float z, Quaternion turn, Vector3 scale) { At = Matrix4x4.TRS(new Vector3(x, y, z), turn, scale); return this; }

        public static Color Hex(string hex, float grain = 0f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var c)) throw new ArgumentException(hex);
            c.a = grain;
            return c;
        }

        int Vertex(Vector3 p, Vector3 n, Color c, float wear)
        {
            positions.Add(At.MultiplyPoint3x4(p));
            normals.Add(At.inverse.transpose.MultiplyVector(n).normalized);
            var worn = Color.Lerp(c, Color.white, wear * Wear);
            worn.a = c.a;
            colors.Add(worn);
            return positions.Count - 1;
        }

        void Quad(int a, int b, int c, int d) => triangles.AddRange(new[] { a, b, c, a, c, d });

        struct Point { public float R, Y, NR, NY, Wear; }

        /// <summary>
        /// Turned on a lathe. Corners go from the bottom of the axis, out, up and back in; each is (radius, height, rounding).
        /// </summary>
        public ToyMesh Turn(int sides, Func<int, Color> paint, params (float r, float y, float round)[] corners)
        {
            var outline = new List<Point>();
            for (int i = 0; i < corners.Length; i++)
            {
                var p = new Vector2(corners[i].r, corners[i].y);
                var into = i > 0 ? (p - new Vector2(corners[i - 1].r, corners[i - 1].y)) : Vector2.zero;
                var outOf = i < corners.Length - 1 ? (new Vector2(corners[i + 1].r, corners[i + 1].y) - p) : Vector2.zero;
                if (i == 0) into = outOf;
                if (i == corners.Length - 1) outOf = into;
                Vector2 n1 = new Vector2(into.y, -into.x).normalized, n2 = new Vector2(outOf.y, -outOf.x).normalized;
                bool end = i == 0 || i == corners.Length - 1;
                float round = end ? 0f : Mathf.Min(corners[i].round, into.magnitude * 0.5f, outOf.magnitude * 0.5f);
                int steps = round > 0f ? 4 : end ? 0 : 1;
                Vector2 from = p - into.normalized * round, to = p + outOf.normalized * round;
                for (int s = 0; s <= steps; s++)
                {
                    float t = steps == 0 ? 0f : (float)s / steps;
                    var q = Vector2.Lerp(Vector2.Lerp(from, p, t), Vector2.Lerp(p, to, t), t);
                    var n = Vector2.Lerp(n1, n2, t).normalized;
                    outline.Add(new Point { R = Mathf.Max(0f, q.x), Y = q.y, NR = n.x, NY = n.y, Wear = round > 0f ? 4f * t * (1f - t) : 0f });
                }
            }
            Spin(sides, outline, paint);
            return this;
        }

        public ToyMesh Turn(int sides, Color paint, params (float r, float y, float round)[] corners) => Turn(sides, _ => paint, corners);

        /// <summary>A disc or post with rounded rims, standing on y.</summary>
        public ToyMesh Disc(int sides, Color paint, float radius, float y, float height, float round) =>
            Turn(sides, paint, (0, y, 0), (radius, y, round), (radius, y + height, round), (0, y + height, 0));

        public ToyMesh Ball(int sides, Color paint, float radius)
        {
            var outline = new List<Point>();
            int steps = Mathf.Max(4, sides / 2);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * (i / (float)steps - 0.5f);
                outline.Add(new Point { R = Mathf.Cos(a) * radius, Y = Mathf.Sin(a) * radius, NR = Mathf.Cos(a), NY = Mathf.Sin(a) });
            }
            Spin(sides, outline, _ => paint);
            return this;
        }

        void Spin(int sides, List<Point> outline, Func<int, Color> paint)
        {
            bool striped = false;
            for (int s = 1; s < sides; s++) striped |= paint(s) != paint(0);
            int Row(int s, Color c)
            {
                float a = 2f * Mathf.PI * s / sides, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                int first = positions.Count;
                foreach (var p in outline) Vertex(new Vector3(p.R * cos, p.Y, p.R * sin), new Vector3(p.NR * cos, p.NY, p.NR * sin), c, p.Wear);
                return first;
            }
            int left = Row(0, paint(0));
            for (int s = 0; s < sides; s++)
            {
                // Stripes need their own vertices, or the colors would blend.
                if (striped && s > 0) left = Row(s, paint(s));
                int right = Row(s + 1, paint(s));
                for (int k = 0; k + 1 < outline.Count; k++) Quad(left + k, left + k + 1, right + k + 1, right + k);
                left = right;
            }
        }

        /// <summary>A box round the current position.</summary>
        public ToyMesh Box(Color paint, Vector3 size, float round)
        {
            var h = size * 0.5f;
            round = Mathf.Min(round, h.x, h.y, h.z);
            var inner = h - Vector3.one * round;
            float[] Steps(float half) => new[] { -half, -half + round * 0.45f, -half + round, half - round, half - round * 0.45f, half };
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    if (sign < 0) (u, v) = (v, u);
                    float[] us = Steps(h[u]), vs = Steps(h[v]);
                    int first = positions.Count;
                    foreach (float y in vs)
                        foreach (float x in us)
                        {
                            var q = Vector3.zero;
                            q[axis] = h[axis] * sign; q[u] = x; q[v] = y;
                            var core = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                            var n = (q - core).normalized;
                            float straight = Mathf.Max(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                            Vertex(core + n * round, n, paint, Mathf.Clamp01((1f - straight) / 0.29f));
                        }
                    for (int j = 0; j < 5; j++)
                        for (int i = 0; i < 5; i++)
                        {
                            int a = first + j * 6 + i;
                            Quad(a, a + 1, a + 7, a + 6);
                        }
                }
            return this;
        }

        /// <summary>A box with sharp edges, for small parts that don't deserve the triangles.</summary>
        public ToyMesh Slab(Color paint, Vector3 center, Vector3 size)
        {
            var h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    if (sign < 0) (u, v) = (v, u);
                    Vector3 n = Vector3.zero, a = Vector3.zero, b = Vector3.zero;
                    n[axis] = sign; a[u] = h[u]; b[v] = h[v];
                    var c = center + n * h[axis];
                    Quad(Vertex(c - a - b, n, paint, 0), Vertex(c + a - b, n, paint, 0), Vertex(c + a + b, n, paint, 0), Vertex(c - a + b, n, paint, 0));
                }
            return this;
        }

        static readonly Dictionary<char, string> letters = new Dictionary<char, string>
        {
            ['C'] = "1111 1000 1000 1000 1111", ['O'] = "1111 1001 1001 1001 1111", ['M'] = "10001 11011 10101 10001 10001", ['I'] = "1 1 1 1 1",
            ['N'] = "1001 1101 1011 1001 1001", ['G'] = "1111 1000 1011 1001 1111", ['S'] = "1111 1000 1111 0001 1111", ['F'] = "1111 1000 1110 1000 1000",
            ['E'] = "1111 1000 1110 1000 1111", ['H'] = "1001 1001 1111 1001 1001", ['Q'] = "1111 1001 1001 1011 1111", ['P'] = "1111 1001 1111 1000 1000",
            ['R'] = "1111 1001 1110 1010 1001", ['A'] = "1111 1001 1111 1001 1001", ['T'] = "111 010 010 010 010", ['L'] = "1000 1000 1000 1000 1111", [' '] = "00 00 00 00 00"
        };

        /// <summary>Raised block letters, read from the -z side, centered on the current position.</summary>
        public ToyMesh Text(string text, Color paint, float height, float thick)
        {
            float cell = height / 5f, width = -cell;
            foreach (char c in text) width += (letters[c].IndexOf(' ', 1) + 1) * cell;
            float x = -width / 2f;
            foreach (char c in text)
            {
                var rows = letters[c].Split(' ');
                if (c == ' ') { x += 3 * cell; continue; }
                for (int r = 0; r < 5; r++)
                    for (int i = 0; i < rows[r].Length; i++)
                    {
                        if (rows[r][i] == '0') continue;
                        int start = i;
                        while (i + 1 < rows[r].Length && rows[r][i + 1] == '1') i++;
                        float w = (i - start + 1) * cell;
                        Slab(paint, new Vector3(x + start * cell + w / 2f, height / 2f - (r + 0.5f) * cell, 0), new Vector3(w, cell, thick));
                    }
                x += (rows[0].Length + 1) * cell;
            }
            return this;
        }

        /// <summary>A flat fan on the ground, 1 m long, opening toward +z.</summary>
        public ToyMesh Fan(float degrees)
        {
            int middle = Vertex(Vector3.zero, Vector3.up, Color.white, 0), last = -1;
            const int steps = 24;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * degrees * (i / (float)steps - 0.5f);
                int next = Vertex(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), Vector3.up, Color.white, 0);
                if (last >= 0) triangles.AddRange(new[] { middle, last, next });
                last = next;
            }
            return this;
        }

        /// <summary>Writes the mesh as an asset. An asset that is already there keeps its references.</summary>
        public Mesh Save(string name)
        {
            const string folder = "Assets/Game/Art/Meshes";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Game/Art", "Meshes");
            string path = $"{folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = !mesh;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
