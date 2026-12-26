using System.Collections.Generic;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>Fake depth: draws a scene that lies behind a wall in a thin slice in front of it. No scene objects here, the tests compile it.</summary>
    internal static class Depth
    {
        /// <summary>The opening, and the slice everything is squeezed into: past the dirt and signs stuck on the wall, behind the poster.</summary>
        internal const float Front = .026f, Deep = .01f, Side = .575f, Bottom = .25f, Top = 2.15f;

        static readonly Vector3[] planes = new Vector3[4];
        static Vector3[] shape = new Vector3[12], other = new Vector3[12];
        static Vector2[] shapeUv = new Vector2[12], otherUv = new Vector2[12];

        /// <summary>
        /// Keeps what can be seen through the opening, then moves every point along its line of sight into the slice.
        /// The depth is squeezed the way a projection does it, so flat stays flat and near still hides far.
        /// </summary>
        internal static void Flatten(Vector3[] p, Vector2[] uv, int[] triangles, float deepest, Vector3 eye, List<Vector3> points, List<Vector2> uvs)
        {
            points.Clear();
            uvs.Clear();
            float near = eye.z - Front, far = eye.z - deepest, squeeze = Deep * far / (far - near - Deep);
            var middle = new Vector3(0, (Bottom + Top) / 2, Front) - eye;
            for (int i = 0; i < 4; i++)
            {
                // The four corners of the opening, turning.
                Vector3 Corner(int c) => new Vector3(c == 1 || c == 2 ? Side : -Side, c >= 2 ? Top : Bottom, Front) - eye;
                var n = Vector3.Cross(Corner(i), Corner((i + 1) % 4)).normalized;
                planes[i] = Vector3.Dot(n, middle) < 0 ? -n : n;
            }
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int ia = triangles[t], ib = triangles[t + 1], ic = triangles[t + 2];
                Vector3 a = p[ia] - eye, b = p[ib] - eye, c = p[ic] - eye;
                // Unity's fronts turn clockwise.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) >= 0) continue;
                shape[0] = a; shape[1] = b; shape[2] = c;
                shapeUv[0] = uv[ia]; shapeUv[1] = uv[ib]; shapeUv[2] = uv[ic];
                int count = 3;
                for (int k = 0; k < 4 && count >= 3; k++) count = Clip(planes[k], count);
                if (count < 3) continue;
                for (int i = 0; i < count; i++) shape[i] = eye + shape[i] * ((near + squeeze) / (squeeze - shape[i].z));
                for (int i = 1; i < count - 1; i++)
                {
                    points.Add(shape[0]); points.Add(shape[i]); points.Add(shape[i + 1]);
                    uvs.Add(shapeUv[0]); uvs.Add(shapeUv[i]); uvs.Add(shapeUv[i + 1]);
                }
            }
        }

        static int Clip(Vector3 plane, int count)
        {
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                int j = i + 1 == count ? 0 : i + 1;
                float a = Vector3.Dot(shape[i], plane), b = Vector3.Dot(shape[j], plane);
                if (a >= 0) { other[kept] = shape[i]; otherUv[kept++] = shapeUv[i]; }
                if (a >= 0 == b >= 0) continue;
                float f = a / (a - b);
                other[kept] = Vector3.LerpUnclamped(shape[i], shape[j], f);
                otherUv[kept++] = Vector2.LerpUnclamped(shapeUv[i], shapeUv[j], f);
            }
            (shape, other) = (other, shape);
            (shapeUv, otherUv) = (otherUv, shapeUv);
            return kept;
        }
    }
}
