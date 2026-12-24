using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>One line of assets/places.csv, in room coordinates.</summary>
    internal sealed class Place
    {
        public string Id, Node;
        public Section Section;
        public Vector3 Position, Plaque;
        public Vector2 PlaqueSize;
        public float Yaw, Top, Pitch;
        public Quaternion Rotation => Quaternion.Euler(0, Yaw, 0);
        public Vector3 Forward => Rotation * Vector3.forward;
    }

    /// <summary>One line of assets/layout.csv: a wall, a lamp, an alcove. Room coordinates.</summary>
    internal sealed class Part
    {
        public string Kind, Name;
        public Vector3 At, Size;
    }

    /// <summary>Meshes, texture, places and fonts. Read once, on the first shop visit.</summary>
    internal static class Model
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        internal static readonly Color WallGlow = new Color(.17f, .145f, .115f), LampGlow = new Color(1, .74f, .4f);
        internal static Material Prop, Linen, Walls, Lamp, Tube, Dust, Paper;
        internal static readonly List<Place> Places = new List<Place>();
        internal static readonly List<Part> Layout = new List<Part>();
        static TMP_FontAsset font;

        internal static Stream Stream(string name) => typeof(Plugin).Assembly.GetManifestResourceStream("TrophyRoom." + name) ?? throw new FileNotFoundException(name);
        static BinaryReader Open(string name) => new BinaryReader(new GZipStream(Stream(name + ".bin.gz"), CompressionMode.Decompress));

        internal static bool Has(string node) => meshes.ContainsKey(node);
        internal static Mesh Mesh(string node) => meshes[node];

        internal static readonly Color Cold = new Color(.66f, .9f, 1);

        internal static void Load()
        {
            if (Prop) return;
            Texture2D tex;
            using (var atlas = Open("room_atlas"))
            {
                if (Encoding.ASCII.GetString(atlas.ReadBytes(4)) != "BMA1") throw new InvalidDataException("atlas");
                int size = atlas.ReadInt32();
                tex = new Texture2D(size, size, TextureFormat.RGB24, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };
                // The file holds the full-size image only; Apply builds the smaller mip levels.
                tex.SetPixelData(atlas.ReadBytes(size * size * 3), 0);
                tex.Apply(true, true);
            }
            ReadMeshes("room_mesh");
            ReadMeshes("entrance_mesh");
            if (Places.Count == 0) { ReadPlaces(); ReadLayout(); }

            Cloth.Load(Stream("room_cloth.bin.gz"));

            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var shader = primitive.GetComponent<Renderer>().sharedMaterial.shader;
            meshes["Speck"] = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            Material Skin(Texture picture, Color glow, float gloss)
            {
                var m = new Material(shader) { mainTexture = picture, hideFlags = HideFlags.HideAndDontSave };
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0);
                if (glow.maxColorComponent > 0 && m.HasProperty("_EmissionMap"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", picture);
                    m.SetColor("_EmissionColor", glow);
                }
                return m;
            }
            Material Make(Color glow, float gloss) => Skin(tex, glow, gloss);
            Walls = Make(WallGlow, .22f);
            // The game darkens the picture after the lights: anything past full white ends up flat grey.
            Lamp = Make(LampGlow, .2f);
            Tube = Make(Cold, .2f);
            Lamp.color = Tube.color = new Color(.12f, .12f, .12f);
            Dust = new Material(shader) { color = new Color(.62f, .58f, .5f), hideFlags = HideFlags.HideAndDontSave };
            Linen = Make(new Color(.13f, .115f, .095f), .04f);
            Prop = Make(new Color(.13f, .115f, .095f), .34f);
            var papers = Entrance.Picture("room_papers.jpg");
            Paper = Skin(papers, WallGlow, .1f);
            Entrance.Load(Skin);
        }

        /// <summary>The house lights: 0 for the usual room, 1 when they are down. The walls glow a little by themselves, so the lamps alone don't make it dark.</summary>
        internal static void House(float down)
        {
            var (tone, glow) = HouseWalls(down);
            Walls.color = Paper.color = tone;
            Walls.SetColor("_EmissionColor", glow);
            Paper.SetColor("_EmissionColor", glow);
            Lamp.SetColor("_EmissionColor", LampGlow * (1 - .72f * down));
        }

        internal static (Color tone, Color glow) HouseWalls(float down)
        {
            float t = 1 - .45f * down;
            return (new Color(t, t, t), WallGlow * (1 - .8f * down));
        }

        static void ReadMeshes(string file)
        {
            using (var r = Open(file))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException("mesh");
                int count = r.ReadInt32();
                Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < count; i++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int n = r.ReadInt32(), len = r.ReadInt32();
                    var positions = new Vector3[n];
                    var normals = new Vector3[n];
                    var uv = new Vector2[n];
                    var indices = new int[len];
                    for (int j = 0; j < n; j++) { positions[j] = V(); normals[j] = V(); uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                    for (int j = 0; j < len; j++) indices[j] = r.ReadInt32();
                    meshes[name] = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, vertices = positions, normals = normals, uv = uv, triangles = indices };
                }
            }
        }

        static void ReadLayout()
        {
            using (var csv = new StreamReader(Stream("layout.csv")))
            {
                csv.ReadLine();
                while (csv.ReadLine() is string line)
                {
                    if (line.Trim() == "") continue;
                    var s = line.Split(',');
                    float F(int i) => float.Parse(s[i], CultureInfo.InvariantCulture);
                    Layout.Add(new Part { Kind = s[0], Name = s[1], At = new Vector3(F(2), F(3), F(4)), Size = new Vector3(F(5), F(6), F(7)) });
                }
            }
        }

        static void ReadPlaces()
        {
            using (var csv = new StreamReader(Stream("places.csv")))
            {
                var columns = csv.ReadLine().Split(',').Select((c, i) => (c.Trim(), i)).ToDictionary(c => c.Item1, c => c.i);
                while (csv.ReadLine() is string line)
                {
                    if (line.Trim() == "") continue;
                    var s = line.Split(',');
                    float F(string column) => float.Parse(s[columns[column]], CultureInfo.InvariantCulture);
                    var p = new Place
                    {
                        Id = s[columns["id"]], Node = s[columns["node"]],
                        Section = (Section)Enum.Parse(typeof(Section), s[columns["section"]], true),
                        Position = new Vector3(F("x"), F("y"), F("z")), Yaw = F("yaw"), Top = F("topY"), Pitch = F("plaquePitch"),
                        Plaque = new Vector3(F("plaqueX"), F("plaqueY"), F("plaqueZ")), PlaqueSize = new Vector2(F("plaqueWidth"), F("plaqueHeight"))
                    };
                    if (!Has(p.Id) || !Has(p.Node) || Catalog.Find(p.Id) == null) { Plugin.Log.LogWarning("No model for " + p.Id); continue; }
                    Places.Add(p);
                }
            }
            foreach (var t in Catalog.All) if (!Places.Any(p => p.Id == t.Id)) Plugin.Log.LogWarning("No place in the room for " + t.Id);
        }

        internal static Transform Child(Transform parent, string name, Vector3 pos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        internal static Transform Draw(Transform parent, string node, Material material, Vector3 pos = default, float yaw = 0)
        {
            var t = Child(parent, node, pos);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = node == "Sheet" ? Cloth.Draped : meshes[node];
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        internal static BoxCollider Solid(Transform parent, Vector3 center, Vector3 size)
        {
            var box = Child(parent, "Solid", center).gameObject.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        /// <summary>Engraved text. It reads from the side its normal points to.</summary>
        internal static TextMeshPro Text(Transform parent, Vector3 pos, Vector3 normal, Vector2 size, float height, Color color)
        {
            if (!font)
            {
                try { font = TMP_Settings.defaultFontAsset; }
                catch (Exception e) { Plugin.Log.LogDebug(e.Message); }
                if (!font) font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
            }
            // A text needs a RectTransform from the start: adding one later replaces the Transform.
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.LookRotation(-normal, Vector3.up);
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            t.rectTransform.sizeDelta = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.enableAutoSizing = true;
            t.fontSizeMin = height * 4;
            t.fontSizeMax = height * 10;
            t.color = color;
            return t;
        }
    }
}
