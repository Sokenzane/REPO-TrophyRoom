using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>
    /// "A trophy is waiting", seen from the shop. Before the poster is peeled, thin golden rays come out from behind it (Aura.cs).
    /// Afterwards, searchlights sweep the end of the tunnel behind the crown, one per waiting trophy up to three, with gold dust in the air.
    /// </summary>
    internal sealed class Beacon
    {
        const float HalfWidth = .6f, Low = .25f, High = 2.15f, Margin = .22f, Breath = 3.4f;
        const int Beams = 3, Motes = 34, Quads = 1 + Beams + Motes;
        static readonly Color Gold = new Color(1, .66f, .16f);
        static Material line, stage;
        static Mesh frame;

        readonly Aura aura;
        readonly MeshRenderer halo, show;
        readonly Mesh drawn;
        readonly Vector3[] points = new Vector3[Quads * 4];
        readonly Vector2[] uv = new Vector2[Quads * 4];
        readonly int[] triangles = new int[Quads * 12];
        readonly List<Vector3> flat = new List<Vector3>(), facing = new List<Vector3>();
        readonly List<Vector2> flatUv = new List<Vector2>();
        readonly List<int> order = new List<int>();
        readonly Vector4[] motes = new Vector4[Motes];
        readonly float[] strength = new float[Beams];
        float level, open;
        int waiting;

        /// <summary>0 when nothing waits. Rises and falls slowly while the poster hangs.</summary>
        internal float Pulse { get; private set; }
        internal float Level => level;

        internal Beacon(Transform root)
        {
            if (!Prepare()) return;
            halo = Add(root, "Halo", frame, line);
            aura = new Aura(root, Paint);
            drawn = new Mesh { name = "Searchlights", hideFlags = HideFlags.HideAndDontSave, bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(1.4f, 2.2f, .5f)) };
            drawn.MarkDynamic();
            show = Add(root, "Searchlights", drawn, stage);
            var r = new System.Random(5);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            for (int i = 0; i < Motes; i++) motes[i] = new Vector4(R(-1, 1), R(-1, 1), R(0, 1), R(.005f, .015f));
            for (int q = 0; q < Quads; q++)
            {
                // Both sides: Depth.cs drops the one turned away.
                int k = q * 4, o = q * 12;
                int[] both = { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
                for (int i = 0; i < 12; i++) triangles[o + i] = k + both[i];
                Rect at = q == 0 ? new Rect(.95f, .95f, 0, 0) : q <= Beams ? new Rect(.02f, .02f, .68f, .96f) : new Rect(.78f, .02f, .2f, .2f);
                uv[k] = new Vector2(at.xMin, at.yMin); uv[k + 1] = new Vector2(at.xMax, at.yMin); uv[k + 2] = new Vector2(at.xMax, at.yMax); uv[k + 3] = new Vector2(at.xMin, at.yMax);
            }
        }

        static MeshRenderer Add(Transform root, string name, Mesh mesh, Material material)
        {
            var go = Model.Child(root, name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
            return r;
        }

        static Texture2D Paint(int w, int h, System.Func<float, float, Color> at)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var p = new Color32[w * h];
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) p[j * w + i] = at((i + .5f) / w, (j + .5f) / h);
            t.SetPixels32(p);
            t.Apply(false, true);
            return t;
        }

        static bool Prepare()
        {
            if (line) return true;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return false;
            float x = HalfWidth + Margin, low = Low - Margin, high = High + Margin;
            line = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Paint(128, 192, (u, v) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(u * 2 - 1) * x - HalfWidth), h = Mathf.Lerp(low, high, v), dy = Mathf.Max(0, Mathf.Max(Low - h, h - High)), d = Mathf.Sqrt(dx * dx + dy * dy);
                var c = Gold;
                c.a = Mathf.Exp(-d / .055f) * Mathf.Clamp01((Margin - d) / .05f);
                return c;
            }) };
            stage = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 2503, mainTexture = Paint(128, 128, (u, v) =>
            {
                // Top right: the dark behind the lights. Left: a beam, from its lamp upwards. Bottom right: a speck of dust.
                if (u > .74f && v > .5f) return new Color(.05f, .02f, .008f, .94f);
                if (u > .74f)
                {
                    float r = new Vector2((u - .88f) / .1f, (v - .12f) / .1f).magnitude;
                    return new Color(1, .82f, .4f, Mathf.Pow(Mathf.Clamp01(1 - r), 1.2f));
                }
                float side = Mathf.Abs((u - .36f) / .34f);
                return new Color(1, .76f, .3f, Mathf.Pow(Mathf.Clamp01((1 - side) / .35f), 1.5f) * (1 - .72f * v) * (.75f + .25f * Mathf.Exp(-side * side * 11)));
            }) };
            frame = new Mesh
            {
                name = "Halo", hideFlags = HideFlags.HideAndDontSave,
                vertices = new[] { new Vector3(x, low, .021f), new Vector3(-x, low, .021f), new Vector3(-x, high, .021f), new Vector3(x, high, .021f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }
            };
            return true;
        }

        /// <summary>count: trophies still under their sheet.</summary>
        internal void Tick(int count, bool opened)
        {
            waiting = Mathf.Min(count, Beams);
            level = Mathf.MoveTowards(level, count > 0 ? 1 : 0, Time.deltaTime / 1.2f);
            open = Mathf.MoveTowards(open, opened ? 1 : 0, Time.deltaTime / .3f);
            Pulse = level * (.5f - .5f * Mathf.Cos(Time.time * Mathf.PI * 2 / Breath));
            for (int i = 0; i < Beams; i++) strength[i] = Mathf.MoveTowards(strength[i], i < waiting ? 1 : 0, Time.deltaTime / 1.5f);
            if (!halo) return;
            // Only a breath of light at the edge: the rays do the talking.
            float edge = (.1f * level + .1f * Pulse) * (1 - open);
            aura.Tick(level * (1 - open));
            halo.enabled = edge > .002f;
            line.color = new Color(1, 1, 1, edge);
            stage.color = new Color(1, 1, 1, level * open);
        }

        void Quad(int q, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = q * 4;
            points[k] = a; points[k + 1] = b; points[k + 2] = c; points[k + 3] = d;
        }

        /// <summary>Called for each picture of the camera, with the tunnel's own depth so that both fit.</summary>
        internal void Draw(bool visible, Vector3 eye, float deepest)
        {
            if (!show) return;
            visible &= level * open > .002f;
            if (show.enabled != visible) show.enabled = visible;
            if (!visible) return;
            float t = Time.time;
            const float back = -3.32f;
            Quad(0, new Vector3(-1.7f, -.1f, back), new Vector3(.8f, -.1f, back), new Vector3(.8f, 2.7f, back), new Vector3(-1.7f, 2.7f, back));
            float spread = 0;
            for (int i = 1; i < Beams; i++) spread += strength[i];
            for (int i = 0; i < Beams; i++)
            {
                float lane = i - spread / 2, angle = (.62f - .06f * spread) * Mathf.Sin(t * .8f + i * 2.1f) + lane * .32f, wide = strength[i];
                var from = new Vector3(-.42f + lane * .1f, .5f, back + .06f + i * .01f);
                var along = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * 1.9f;
                var across = new Vector3(Mathf.Cos(angle), -Mathf.Sin(angle));
                Quad(1 + i, from - across * .035f * wide, from + across * .035f * wide, from + along + across * .235f * wide, from + along - across * .235f * wide);
            }
            for (int i = 0; i < Motes; i++)
            {
                // Drifting slowly out of the tunnel, wider as it widens.
                var m = motes[i];
                float f = Mathf.Repeat(m.z - t * .018f, 1), fade = Mathf.Clamp01(Mathf.Min(f, 1 - f) * 8);
                var p = new Vector3(-.4f * f * f + (m.x * .46f + .05f * Mathf.Sin(t * .5f + i)) * (1 - .4f * f), 1.2f + (m.y * .7f + .06f * Mathf.Sin(t * .37f + i * 2)) * (1 - .45f * f), -.1f - 3 * f);
                var to = (eye - p).normalized;
                var right = Vector3.Cross(Vector3.up, to).normalized * (m.w * fade);
                var up = Vector3.Cross(to, right);
                Quad(1 + Beams + i, p - right - up, p + right - up, p + right + up, p - right + up);
            }
            Depth.Flatten(points, uv, triangles, deepest, eye, flat, flatUv);
            for (int i = order.Count; i < flat.Count; i++) { order.Add(i); facing.Add(Vector3.forward); }
            drawn.Clear(true);
            drawn.SetVertices(flat);
            drawn.SetNormals(facing, 0, flat.Count);
            drawn.SetUVs(0, flatUv);
            drawn.SetTriangles(order, 0, flat.Count, 0, false);
        }

        internal void Dispose()
        {
            if (drawn) Object.Destroy(drawn);
            aura?.Dispose();
        }
    }
}
