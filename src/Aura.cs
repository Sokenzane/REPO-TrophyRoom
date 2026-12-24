using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>Thin golden rays from behind the poster, uneven and slow, with a little dust. They lie flat on the wall.</summary>
    internal sealed class Aura
    {
        const int Rays = 40, Rows = 5, Motes = 10, Points = Rays * Rows * 2 + Motes * 4;
        const float Half = .6f, Low = .23f, High = 2.17f, Middle = 1.2f, Loop = 8, Plane = .022f;
        static readonly Color Pale = new Color(1, .84f, .5f), Gold = new Color(1, .66f, .2f);
        static Material light;

        struct Ray
        {
            public Vector2 From;
            public float Angle, Width, Length, Power, Phase, Turn, Sway;
            public int Beat;
        }

        struct Mote
        {
            public Vector2 From, Speed;
            public float Start, Size, Phase;
        }

        readonly Ray[] rays = new Ray[Rays];
        readonly Mote[] motes = new Mote[Motes];
        readonly Vector3[] points = new Vector3[Points];
        readonly Color[] colors = new Color[Points];
        readonly Mesh mesh;
        readonly MeshRenderer show;

        internal Aura(Transform root, System.Func<int, int, System.Func<float, float, Color>, Texture2D> paint)
        {
            if (!light)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader) return;
                // Left: a ray seen across, soft on both sides. Right: a speck of dust.
                light = new Material(shader)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    mainTexture = paint(64, 32, (u, v) =>
                    {
                        if (u < .5f) return new Color(1, 1, 1, Mathf.Clamp01(Mathf.Exp(-Mathf.Pow((u - .25f) / .09f, 2)) * 1.01f - .01f));
                        return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - new Vector2((u - .75f) / .22f, (v - .5f) / .44f).magnitude), 1.3f));
                    })
                };
            }
            var r = new System.Random(5);
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            float tall = High - Low, wide = Half * 2, round = 2 * (tall + wide);
            for (int i = 0; i < Rays; i++)
            {
                // Evenly around the edge, give or take, each pointing away from the middle.
                float s = Mathf.Repeat((i + R(-.4f, .4f)) / Rays * round, round);
                var p = s < wide ? new Vector2(s - Half, High) : s < wide + tall ? new Vector2(Half, High - (s - wide)) : s < 2 * wide + tall ? new Vector2(Half - (s - wide - tall), Low) : new Vector2(-Half, Low + (s - 2 * wide - tall));
                float core = Middle + .5f * Mathf.Clamp(p.y - Middle, -1, 1);
                rays[i] = new Ray
                {
                    From = p, Angle = Mathf.Atan2(p.y - core, p.x), Width = R(.5f, 1.5f) * .024f, Length = (.1f + .2f * Mathf.Pow(R(0, 1), 1.6f)) * 1.9f,
                    Power = R(.45f, 1), Phase = R(0, 6.28f), Turn = R(0, 6.28f), Sway = R(.02f, .06f) * (i % 2 == 0 ? 1 : -1), Beat = 1 + r.Next(2)
                };
            }
            for (int i = 0; i < Motes; i++)
            {
                float t = R(0, 1);
                int side = r.Next(3);
                var way = side == 0 ? new Vector2(-1, .35f) : side == 1 ? new Vector2(1, .35f) : Vector2.up;
                var from = side == 2 ? new Vector2(Mathf.Lerp(-Half, Half, t), High) : new Vector2(side == 0 ? -Half : Half, Mathf.Lerp(Low, High, t));
                motes[i] = new Mote { From = from, Speed = way * R(.25f, .5f), Start = R(0, 1), Size = R(.011f, .019f), Phase = R(0, 6.28f) };
            }

            var uv = new Vector2[Points];
            var order = new int[(Rays * (Rows - 1) + Motes) * 6];
            int n = 0;
            void Face(int a, int b, int c, int d) { order[n++] = a; order[n++] = b; order[n++] = c; order[n++] = b; order[n++] = d; order[n++] = c; }
            for (int i = 0; i < Rays; i++)
                for (int j = 0; j < Rows; j++)
                {
                    int k = (i * Rows + j) * 2;
                    uv[k] = new Vector2(.02f, .5f);
                    uv[k + 1] = new Vector2(.48f, .5f);
                    if (j > 0) Face(k - 2, k - 1, k, k + 1);
                }
            for (int i = 0; i < Motes; i++)
            {
                int k = Rays * Rows * 2 + i * 4;
                uv[k] = new Vector2(.52f, .02f); uv[k + 1] = new Vector2(.98f, .02f); uv[k + 2] = new Vector2(.52f, .98f); uv[k + 3] = new Vector2(.98f, .98f);
                Face(k, k + 1, k + 2, k + 3);
            }
            mesh = new Mesh { name = "Aura", hideFlags = HideFlags.HideAndDontSave, vertices = points, uv = uv, triangles = order, bounds = new Bounds(new Vector3(0, Middle, 0), new Vector3(2.6f, 3.4f, .1f)) };
            mesh.MarkDynamic();
            var go = Model.Child(root, "Aura").gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            show = go.AddComponent<MeshRenderer>();
            show.sharedMaterial = light;
            show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            show.enabled = false;
        }

        internal void Tick(float level)
        {
            if (!show) return;
            bool on = level > .002f;
            if (show.enabled != on) show.enabled = on;
            if (!on) return;
            float f = Time.time / Loop * Mathf.PI * 2, breath = level * (.72f + .28f * Mathf.Sin(f * 2));
            for (int i = 0; i < Rays; i++)
            {
                var r = rays[i];
                float angle = r.Angle + r.Sway * Mathf.Sin(f + r.Turn), length = r.Length * (.8f + .2f * Mathf.Sin(f * r.Beat + r.Turn));
                float power = .74f * breath * r.Power * (.55f + .45f * Mathf.Sin(f * r.Beat + r.Phase));
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var across = new Vector2(-way.y, way.x);
                for (int j = 0; j < Rows; j++)
                {
                    // It starts a little under the paper, opens, and dies out.
                    float t = j / (Rows - 1f), far = length * t - .03f, half = r.Width * (.6f + 2.2f * Mathf.Max(0, far)) * 2.6f;
                    var c = r.From + way * far;
                    int k = (i * Rows + j) * 2;
                    points[k] = new Vector3(c.x - across.x * half, c.y - across.y * half, Plane);
                    points[k + 1] = new Vector3(c.x + across.x * half, c.y + across.y * half, Plane);
                    float a = power * Mathf.Pow(1 - t, 1.7f);
                    var tint = Color.Lerp(Gold, Pale, a);
                    tint.a = a;
                    colors[k] = colors[k + 1] = tint;
                }
            }
            for (int i = 0; i < Motes; i++)
            {
                var m = motes[i];
                float t = Mathf.Repeat(Time.time / Loop + m.Start, 1);
                var c = m.From + m.Speed * t + Vector2.right * (.03f * Mathf.Sin(f + m.Phase));
                int k = Rays * Rows * 2 + i * 4;
                for (int q = 0; q < 4; q++)
                {
                    points[k + q] = new Vector3(c.x + (q % 2 == 0 ? -m.Size : m.Size), c.y + (q < 2 ? -m.Size : m.Size), Plane + .002f);
                    colors[k + q] = new Color(Pale.r, Pale.g, Pale.b, .8f * level * Mathf.Sin(Mathf.PI * t));
                }
            }
            mesh.vertices = points;
            mesh.colors = colors;
        }

        internal void Dispose()
        {
            if (mesh) Object.Destroy(mesh);
        }
    }
}
