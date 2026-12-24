using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>
    /// The sheet: a real cloth simulation, computed once by tools/blender/cloth.py and played back here. It was draped over the
    /// outline of all the trophies together, so none of them sticks out, whatever is underneath.
    /// </summary>
    internal static class Cloth
    {
        /// <summary>Seconds after which nothing hides the trophy any more.</summary>
        internal const float Bare = .95f;
        internal static float Length { get; private set; }
        internal static Mesh Draped { get; private set; }
        internal static Mesh Fallen { get; private set; }

        static Vector3[][] frames;
        static byte[][] shades;
        static float[] side;
        static float clean, dark;
        static int count, rate;
        static int[] everything;
        static Vector3[] points;
        static Vector2[] tints;

        internal static void Load(Stream file)
        {
            if (frames != null) return;
            using (var r = new BinaryReader(new GZipStream(file, CompressionMode.Decompress)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMC1") throw new InvalidDataException("cloth");
                count = r.ReadInt32();
                int length = r.ReadInt32();
                rate = r.ReadInt32();
                Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                Vector3 low = V(), size = V() / 32767;
                clean = r.ReadSingle();
                dark = r.ReadSingle();
                side = new float[count];
                for (int i = 0; i < count; i++) side[i] = r.ReadSingle();
                var lists = new int[3][];
                for (int l = 0; l < 3; l++)
                {
                    lists[l] = new int[r.ReadInt32()];
                    for (int i = 0; i < lists[l].Length; i++) lists[l][i] = r.ReadUInt16();
                }
                // Each frame is the difference with the one before.
                var q = new int[3, count];
                var all = new Vector3[length][];
                for (int f = 0; f < length; f++)
                {
                    for (int a = 0; a < 3; a++) for (int i = 0; i < count; i++) q[a, i] += r.ReadInt16();
                    all[f] = new Vector3[count];
                    for (int i = 0; i < count; i++) all[f][i] = low + new Vector3(q[0, i] * size.x, q[1, i] * size.y, q[2, i] * size.z);
                }
                shades = new byte[length][];
                for (int f = 0; f < length; f++)
                {
                    shades[f] = r.ReadBytes(count * 2);
                    if (f > 0) for (int i = 0; i < count * 2; i++) shades[f][i] += shades[f - 1][i];
                }
                frames = all;
                Length = (length - 1f) / rate;
                everything = lists[0];
                points = new Vector3[count * 2];
                tints = new Vector2[count * 2];
                Draped = Make("Sheet", 0, lists[1]);
                Fallen = Make("SheetFallen", Length, lists[2]);
            }
        }

        static Mesh Make(string name, float time, int[] triangles)
        {
            Fill(time);
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, vertices = points, uv = tints, triangles = triangles };
            // The normals come from the whole cloth, not only from the triangles this pose needs.
            var whole = new Mesh { vertices = points, triangles = everything };
            whole.RecalculateNormals();
            m.normals = whole.normals;
            UnityEngine.Object.Destroy(whole);
            return m;
        }

        internal static Mesh Moving()
        {
            Fill(0);
            var m = new Mesh { name = "SheetMoving", hideFlags = HideFlags.HideAndDontSave };
            m.MarkDynamic();
            m.vertices = points;
            m.uv = tints;
            m.triangles = everything;
            m.RecalculateNormals();
            // Large enough for the whole fall: no need to measure it again on every frame.
            m.bounds = new Bounds(new Vector3(0, -.2f, .4f), new Vector3(3, 2.6f, 3));
            return m;
        }

        internal static void Pose(Mesh m, float time)
        {
            Fill(time);
            m.vertices = points;
            m.uv = tints;
            m.RecalculateNormals();
        }

        static void Fill(float time)
        {
            float f = Mathf.Clamp(time * rate, 0, frames.Length - 1);
            int k = Mathf.Min((int)f, frames.Length - 2);
            f -= k;
            Vector3[] a = frames[k], b = frames[k + 1];
            byte[] s = shades[k], t = shades[k + 1];
            float scale = (dark - clean) / 255;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = a[i], d = b[i];
                p.x += (d.x - p.x) * f; p.y += (d.y - p.y) * f; p.z += (d.z - p.z) * f;
                // The same point carries the front and the back of the cloth.
                points[i] = points[i + count] = p;
                tints[i] = new Vector2(side[i], clean + scale * (s[i] + (t[i] - s[i]) * f));
                int j = i + count;
                tints[j] = new Vector2(side[i], clean + scale * (s[j] + (t[j] - s[j]) * f));
            }
        }
    }
}
