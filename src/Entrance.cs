using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>
    /// The poster and the hole behind it. The shop's walls can't be cut, so the tunnel is flattened just in front of the wall on every
    /// frame, from where the camera is: it looks as deep as a real one. An invisible veil hides it everywhere but in the hole.
    /// The paper is a simulation computed once by tools/blender/paper.py and played back here.
    /// </summary>
    internal sealed class Entrance
    {
        /// <summary>Seconds after which one can go through.</summary>
        internal const float Free = 1.75f;
        /// <summary>The poster at full size, with a little room around, and the smaller one that fits in the shop's wooden boards.</summary>
        internal const float HalfWidth = .64f, Low = .19f, High = 2.21f, SmallScale = .7f;
        const float Seen = 16;

        // ---- Shared by every visit ----

        static readonly Color Paper = new Color(.14f, .13f, .115f);
        static Vector3[][] frames;
        static float length;
        static int rate;
        static Vector2[] paperUv;
        static int[] paperTriangles;
        static Material tunnelMaterial, paperMaterial, veilMaterial;
        static Texture2D english, french;
        static Vector3[] deepPoints;
        static Vector2[] deepUv;
        static int[] deepTriangles;
        static float deepest;

        internal static Texture2D Picture(string name)
        {
            using (var s = Model.Stream(name))
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                var t = new Texture2D(2, 2, TextureFormat.RGB24, true) { hideFlags = HideFlags.HideAndDontSave };
                t.LoadImage(m.ToArray(), true);
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 8;
                t.wrapMode = TextureWrapMode.Clamp;
                return t;
            }
        }

        internal static void Load(Func<Texture, Color, float, Material> make)
        {
            if (frames != null) return;
            var tunnel = Model.Mesh("Tunnel");
            deepPoints = tunnel.vertices;
            deepUv = tunnel.uv;
            deepTriangles = tunnel.triangles;
            foreach (var p in deepPoints) deepest = Mathf.Min(deepest, p.z);
            tunnelMaterial = make(Picture("entrance_tunnel.png"), Color.white, 0);
            tunnelMaterial.color = Color.black;
            tunnelMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            tunnelMaterial.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            // Drawn after the walls and the broken edge, in this order: the veil only leaves its depth, which stops the tunnel.
            veilMaterial = make(Texture2D.blackTexture, Color.black, 0);
            veilMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            veilMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            veilMaterial.SetInt("_ZWrite", 1);
            veilMaterial.renderQueue = 2501;
            tunnelMaterial.renderQueue = 2502;
            english = Picture("poster_en.png");
            french = Picture("poster_fr.png");
            paperMaterial = make(english, Paper, .06f);
            using (var r = new BinaryReader(new GZipStream(Model.Stream("entrance_paper.bin.gz"), CompressionMode.Decompress)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMP1") throw new InvalidDataException("paper");
                int n = r.ReadInt32(), side = n + 1, count = side * side, total = r.ReadInt32();
                rate = r.ReadInt32();
                Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                Vector3 low = V(), size = V() / 32767;
                var q = new int[3, count];
                var all = new Vector3[total][];
                for (int f = 0; f < total; f++)
                {
                    for (int a = 0; a < 3; a++) for (int i = 0; i < count; i++) q[a, i] += r.ReadInt16();
                    all[f] = new Vector3[count];
                    for (int i = 0; i < count; i++) all[f][i] = low + new Vector3(q[0, i] * size.x, q[1, i] * size.y, q[2, i] * size.z);
                }
                paperUv = new Vector2[count * 2];
                for (int i = 0; i < count; i++)
                {
                    float u = i % side / (float)n, v = i / side / (float)n;
                    // The picture's last rows are the back of the paper.
                    paperUv[i] = new Vector2(u, .052f + .948f * v);
                    paperUv[i + count] = new Vector2(u, .008f + .03f * v);
                }
                var t = new List<int>(n * n * 12);
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = j * side + i, b = a + 1, c = b + side, d = a + side;
                        t.AddRange((i + j) % 2 == 0 ? new[] { a, c, b, a, d, c } : new[] { a, d, b, b, d, c });
                    }
                // Seen from the shop, the picture's left is on +x.
                var w = all[0];
                bool front = Vector3.Cross(w[t[1]] - w[t[0]], w[t[2]] - w[t[0]]).z > 0;
                int half = t.Count;
                for (int i = 0; i < half; i += 3)
                {
                    if (!front) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                    t.Add(t[i] + count); t.Add(t[i + 2] + count); t.Add(t[i + 1] + count);
                }
                paperTriangles = t.ToArray();
                length = (total - 1f) / rate;
                frames = all;
            }
        }

        // ---- This visit ----

        readonly Transform root;
        readonly Mesh paper, tunnel;
        readonly Renderer hole;
        readonly Transform edge;
        readonly Light glow;
        readonly Vector3[] posed;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> order = new List<int>();
        readonly List<Vector3> facing = new List<Vector3>();
        readonly Beacon beacon;
        Vector3 lastEye;
        float opened = -1;
        bool settled;

        internal bool Open => opened >= 0;
        internal bool Passable => Open && Time.time - opened >= Free;

        internal Entrance(Transform parent, bool open, bool small, bool boards)
        {
            root = Model.Child(parent, "Poster and hole");
            if (small) root.localScale = Vector3.one * SmallScale;
            edge = Model.Child(root, "Edge");
            string matter = boards ? "Wood" : "Stone";
            Model.Draw(edge, "Rim" + matter, Model.Prop);
            Model.Draw(edge, "Veil" + matter, veilMaterial).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!boards) Model.Draw(edge, "Cracks", Model.Prop);
            edge.gameObject.SetActive(open);

            tunnel = new Mesh { name = "Tunnel", hideFlags = HideFlags.HideAndDontSave, bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(1.4f, 2.2f, .5f)) };
            tunnel.MarkDynamic();
            hole = Show("Tunnel", tunnel, tunnelMaterial);
            hole.enabled = false;

            posed = new Vector3[frames[0].Length * 2];
            paper = new Mesh { name = "Poster", hideFlags = HideFlags.HideAndDontSave };
            paper.MarkDynamic();
            Pose(open ? length : 0);
            paper.uv = paperUv;
            paper.triangles = paperTriangles;
            paper.RecalculateNormals();
            // Large enough for the whole fall.
            paper.bounds = new Bounds(new Vector3(.2f, 1.1f, .45f), new Vector3(2, 2.4f, 1.2f));
            Show("Poster", paper, paperMaterial);

            glow = Model.Child(root, "Glow", new Vector3(0, 1.15f, .5f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.6f;
            glow.color = new Color(1, .66f, .32f);
            glow.shadows = LightShadows.None;
            glow.intensity = 0;
            beacon = new Beacon(root);
            if (open) { opened = Time.time - 60; settled = true; }
            Camera.onPreCull += Flatten;
        }

        Renderer Show(string name, Mesh mesh, Material material)
        {
            var go = Model.Child(root, name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        internal void Peel()
        {
            if (Open) return;
            opened = Time.time;
            edge.gameObject.SetActive(true);
            Sound.Play(Cue.Peel, root.TransformPoint(new Vector3(0, 1.4f, .2f)));
        }

        /// <summary>waiting: trophies nobody has uncovered yet.</summary>
        internal void Tick(int waiting)
        {
            beacon.Tick(waiting, Open);
            // The paper is thin: a little of the light comes through.
            float through = Open ? 0 : .25f * beacon.Level + .75f * beacon.Pulse;
            paperMaterial.SetColor("_EmissionColor", Color.Lerp(Paper, new Color(.42f, .31f, .16f), through));
            var art = Lang.French ? french : english;
            if (paperMaterial.mainTexture != art)
            {
                paperMaterial.mainTexture = art;
                paperMaterial.SetTexture("_EmissionMap", art);
            }
            glow.intensity = .55f * beacon.Pulse;
            if (!Open) return;
            float t = Time.time - opened;
            glow.intensity = (1.1f + .5f * beacon.Level) * Mathf.SmoothStep(0, 1, t / Free);
            if (settled) return;
            Pose(t);
            paper.RecalculateNormals();
            settled = t >= length;
        }

        void Pose(float time)
        {
            float f = Mathf.Clamp(time * rate, 0, frames.Length - 1);
            int k = Mathf.Min((int)f, frames.Length - 2), count = frames[0].Length;
            f -= k;
            Vector3[] a = frames[k], b = frames[k + 1];
            for (int i = 0; i < count; i++) posed[i] = posed[i + count] = Vector3.LerpUnclamped(a[i], b[i], f);
            paper.vertices = posed;
        }

        // ---- The tunnel ----

        void Flatten(Camera cam)
        {
            if (!root || !Open || !cam || cam != Camera.main) return;
            var eye = root.InverseTransformPoint(cam.transform.position);
            bool visible = eye.z > Depth.Front + .03f && eye.sqrMagnitude < Seen * Seen;
            if (hole.enabled != visible) { hole.enabled = visible; lastEye = Vector3.positiveInfinity; }
            beacon.Draw(visible, eye, deepest);
            if (!visible || (eye - lastEye).sqrMagnitude < 1e-8f) return;
            lastEye = eye;
            Depth.Flatten(deepPoints, deepUv, deepTriangles, deepest, eye, points, uvs);
            for (int i = order.Count; i < points.Count; i++) { order.Add(i); facing.Add(Vector3.forward); }
            tunnel.Clear(true);
            tunnel.SetVertices(points);
            tunnel.SetNormals(facing, 0, points.Count);
            tunnel.SetUVs(0, uvs);
            tunnel.SetTriangles(order, 0, points.Count, 0, false);
        }

        internal void Dispose()
        {
            Camera.onPreCull -= Flatten;
            beacon.Dispose();
            if (paper) Object.Destroy(paper);
            if (tunnel) Object.Destroy(tunnel);
        }
    }
}
