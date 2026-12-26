using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>The projector over a new trophy that is still under its sheet: a lamp on the ceiling, its light and the beam one sees in the dusty air.</summary>
    internal sealed class Spotlight
    {
        const float Below = .44f, Ahead = .62f, Angle = 40, Rows = 10;
        static readonly Color Warm = new Color(1, .9f, .7f);
        static Material air;
        static Mesh pattern;

        readonly GameObject rig;
        readonly Transform beam;
        readonly MeshRenderer glow;
        readonly Light light;
        readonly Mesh mesh;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3 lamp, dir;
        readonly float length;
        readonly Vector3[] points = new Vector3[(int)(Rows + 1) * 2];
        readonly Color[] colors = new Color[(int)(Rows + 1) * 2];
        float level;

        /// <summary>0 when off, 1 when the light is full.</summary>
        internal float Level => level;

        internal Spotlight(Transform exhibit, float top, float ceiling)
        {
            var root = Model.Child(exhibit, "Spotlight", new Vector3(0, ceiling - Below, Ahead));
            rig = root.gameObject;
            lamp = root.position;
            var target = exhibit.position + Vector3.up * (top + .16f);
            dir = (target - lamp).normalized;
            length = (target - lamp).magnitude + .5f;
            Model.Draw(root, "SpotArm", Model.Prop);
            var head = Model.Child(root, "Head");
            head.rotation = Quaternion.FromToRotation(Vector3.down, dir);
            Model.Draw(head, "SpotHead", Model.Prop);
            glow = Model.Draw(head, "SpotGlow", Model.Lamp).GetComponent<MeshRenderer>();

            light = Model.Child(root, "Light").gameObject.AddComponent<Light>();
            light.transform.rotation = Quaternion.LookRotation(dir, exhibit.forward);
            light.type = LightType.Spot;
            light.spotAngle = Angle;
            light.innerSpotAngle = Angle * .55f;
            light.range = length + 1.6f;
            light.color = Warm;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.intensity = 0;

            if (!Air()) return;
            beam = Model.Child(null, "Beam");
            beam.SetParent(root, true);
            beam.rotation = Quaternion.identity;
            beam.position = lamp;
            mesh = Object.Instantiate(pattern);
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.MarkDynamic();
            mesh.bounds = new Bounds(dir * length / 2, Vector3.one * (length + 1));
            beam.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = beam.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = air;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static bool Air()
        {
            if (air) return true;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return false;
            const int w = 64;
            // Bright in the middle, nothing at the edges.
            var t = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var p = new Color32[w];
            for (int i = 0; i < w; i++)
            {
                float x = (i + .5f) / w * 2 - 1, a = 1 - x * x;
                p[i] = new Color32(255, 255, 255, (byte)(255 * a * a));
            }
            t.SetPixels32(p);
            t.Apply(false, true);
            air = new Material(shader) { mainTexture = t, hideFlags = HideFlags.HideAndDontSave };
            int n = (int)Rows;
            var uv = new Vector2[(n + 1) * 2];
            var order = new int[n * 6];
            for (int i = 0; i <= n; i++) { uv[i * 2] = new Vector2(0, .5f); uv[i * 2 + 1] = new Vector2(1, .5f); }
            for (int i = 0; i < n; i++)
            {
                int k = i * 2, o = i * 6;
                order[o] = k; order[o + 1] = k + 1; order[o + 2] = k + 2;
                order[o + 3] = k + 1; order[o + 4] = k + 3; order[o + 5] = k + 2;
            }
            pattern = new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = new Vector3[uv.Length], uv = uv, triangles = order };
            return true;
        }

        /// <summary>On in a second, off in three, once the sheet is gone. It never goes out while it waits, but swells when its turn comes.</summary>
        internal void Tick(bool on, bool visible, Vector3 eye, float swell)
        {
            level = Mathf.MoveTowards(level, on ? 1 : 0, Time.deltaTime / (on ? 1 : 3));
            if (rig.activeSelf != visible) rig.SetActive(visible);
            if (!visible) return;
            float soft = Mathf.SmoothStep(0, 1, level);
            light.enabled = level > 0;
            light.intensity = (3.6f + 1.6f * swell) * soft;
            block.SetColor("_EmissionColor", Warm * (.12f + .88f * soft));
            glow.SetPropertyBlock(block);
            if (!beam) return;
            if (beam.gameObject.activeSelf != level > 0) beam.gameObject.SetActive(level > 0);
            if (level <= 0) return;
            // A flat strip that always faces the eye, a little in front of the sheet: it reads as a cone of light.
            var to = eye - (lamp + dir * length * .6f);
            var across = Vector3.Cross(dir, to).normalized;
            var toward = Vector3.Cross(across, dir);
            if (Vector3.Dot(toward, to) < 0) toward = -toward;
            // Not a wall of fog when one stands in it.
            float strength = (.38f + .24f * swell) * soft * Mathf.Clamp01((Vector3.Cross(dir, to).magnitude - .35f) / .9f);
            for (int i = 0; i <= (int)Rows; i++)
            {
                float f = i / Rows, along = .1f + (length - .1f) * f, half = .085f + along * .265f;
                var c = dir * along + toward * Mathf.Min(half * .8f, .4f);
                points[i * 2] = c - across * half;
                points[i * 2 + 1] = c + across * half;
                var tint = Warm;
                tint.a = strength * Mathf.Pow(1 - f, .6f) * Mathf.Min(1, .55f + f * 3);
                colors[i * 2] = colors[i * 2 + 1] = tint;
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
