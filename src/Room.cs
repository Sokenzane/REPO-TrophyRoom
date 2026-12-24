using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TrophyRoom
{
    /// <summary>The way in and the room below, as seen on this machine.</summary>
    internal sealed class Room
    {
        internal const float Depth = 42;
        internal static readonly Vector3 Exit = new Vector3(-1.05f, 1.15f, 4.74f);
        static readonly float[] Bright = { 2.3f, 2.15f, 2.25f };
        static readonly Color Ink = new Color(.1f, .062f, .028f), Faded = new Color(.23f, .165f, .09f);

        internal sealed class Exhibit
        {
            public Place Place;
            public Trophy Trophy;
            public Transform Root, Award;
            public MeshFilter Sheet;
            public Mesh Moving;
            public MeshRenderer Shine;
            public TextMeshPro Plaque;
            public float Start = -1, Glow, Shone = -1;
            public bool Open, Lit;
            /// <summary>Won, still under its sheet, waiting for somebody to pull it.</summary>
            public bool Fresh;
            public float Asked = -10, Bright = -1;
            public Spotlight Projector;
            public MeshRenderer Cloth;
            public string Label;
            public Vector3 Center;
        }

        internal readonly List<Exhibit> Exhibits = new List<Exhibit>();
        internal readonly Vector3 Origin;
        readonly Transform root, room, door;
        /// <summary>The poster and its hole. Null when there was only room for the floor sign.</summary>
        internal readonly Entrance Way;
        readonly List<Light> lights = new List<Light>();
        readonly Light tube, spot;
        readonly Renderer tubeMesh;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<(Transform t, Vector3 speed, float until)> dust = new List<(Transform, Vector3, float)>();
        float dim;
        readonly Queue<(Exhibit e, float at)> queue = new Queue<(Exhibit, float)>();
        float flash;
        bool shown = true, shame = true;
        string language;

        internal bool Busy => queue.Count > 0 || Exhibits.Any(e => e.Start >= 0);

        internal Room(Snapshot s)
        {
            Model.Load();
            var at = new Vector3(s.X, s.Y, s.Z);
            Origin = at + Vector3.down * Depth;
            root = Model.Child(null, "TrophyRoom");
            door = Model.Child(root, "TrophyEntrance", at);
            door.localRotation = Quaternion.Euler(0, s.Yaw, 0);
            if (s.Sign)
            {
                Model.Draw(door, "FloorSign", Model.Prop);
                Model.Solid(door, new Vector3(0, .53f, 0), new Vector3(.5f, 1.06f, .34f));
            }
            else Way = new Entrance(door, s.Open, s.Small, s.Boards);

            room = Model.Child(root, "Room", Origin);
            Model.Draw(room, "Room", Model.Walls);
            Model.Draw(room, "Exit", Model.Prop);
            Model.Draw(room, "Lamps", Model.Lamp);
            tubeMesh = Model.Draw(room, "ShameTube", Model.Tube).GetComponent<Renderer>();
            var warm = new Color(1, .76f, .5f);
            lights.Add(Lamp(room, new Vector3(-1.05f, 2.7f, 1.6f), Bright[0], 9, warm));
            lights.Add(Lamp(room, new Vector3(-1.05f, 2.7f, -1.7f), Bright[1], 8.5f, warm));
            lights.Add(Lamp(room, new Vector3(4.43f, 2.7f, 0), Bright[2], 9, new Color(1, .82f, .62f)));
            tube = Lamp(room, new Vector3(-2.15f, 2.35f, -3.55f), 1.7f, 5.5f, new Color(.72f, .88f, .94f));
            lights.Add(tube);
            spot = Lamp(room, Vector3.zero, 0, 2.6f, new Color(1, .86f, .62f));
            spot.renderMode = LightRenderMode.ForcePixel;
            lights.Add(spot);

            // Floor, ceiling, walls, then the furniture nobody should walk through.
            Model.Solid(room, new Vector3(0, -.25f, 0), new Vector3(14, .5f, 11));
            Model.Solid(room, new Vector3(0, 4.05f, 0), new Vector3(14, .5f, 11));
            for (int i = -1; i <= 1; i += 2)
            {
                Model.Solid(room, new Vector3(i * 6.75f, 1.9f, 0), new Vector3(.5f, 4.4f, 11));
                Model.Solid(room, new Vector3(0, 1.9f, i * 5.25f), new Vector3(14, 4.4f, .5f));
                Model.Solid(room, new Vector3(2.32f, 1.9f, i * 4.68f), new Vector3(.48f, 3.8f, .48f));
            }
            Model.Solid(room, new Vector3(-1.05f, 1.2f, 4.85f), new Vector3(1.42f, 2.4f, .3f));
            Model.Solid(room, new Vector3(-5.49f, .5f, .29f), new Vector3(.24f, 1, 1.5f));
            Model.Solid(room, new Vector3(-6.02f, .5f, 3.45f), new Vector3(.8f, 1, .8f));
            Model.Solid(room, new Vector3(-5.58f, .5f, 4.38f), new Vector3(1.55f, 1, .9f));

            foreach (var p in Model.Places) Build(p);
            Show(false);
        }

        static Light Lamp(Transform parent, Vector3 pos, float intensity, float range, Color color)
        {
            var l = Model.Child(parent, "Lamp", pos).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.intensity = intensity;
            l.range = range;
            l.color = color;
            l.shadows = LightShadows.None;
            return l;
        }

        void Build(Place p)
        {
            var e = new Exhibit { Place = p, Trophy = Catalog.Find(p.Id), Root = Model.Child(room, p.Id, p.Position) };
            e.Root.localRotation = p.Rotation;
            bool frame = p.Node == "ShameFrame";
            Model.Draw(e.Root, p.Node, Model.Prop);
            Model.Solid(e.Root, new Vector3(0, frame ? 1.15f : .54f, .02f), frame ? new Vector3(1.14f, 2.3f, .74f) : new Vector3(.74f, 1.08f, .74f));
            e.Award = Model.Draw(e.Root, p.Id, Model.Prop, new Vector3(0, p.Top, 0));
            e.Shine = e.Award.GetComponent<MeshRenderer>();
            e.Award.gameObject.SetActive(false);
            e.Sheet = Model.Draw(e.Root, "Sheet", Model.Linen, new Vector3(0, p.Top, 0)).GetComponent<MeshFilter>();
            e.Cloth = e.Sheet.GetComponent<MeshRenderer>();
            // Every other sheet is mirrored, so that two neighbours don't fall alike.
            if (Exhibits.Count % 2 == 1) e.Sheet.transform.localScale = new Vector3(-1, 1, 1);
            float a = -p.Pitch * Mathf.Deg2Rad;
            var normal = p.Rotation * new Vector3(0, Mathf.Sin(a), Mathf.Cos(a));
            e.Plaque = Model.Text(room, p.Plaque + normal * .002f, normal, new Vector2(p.PlaqueSize.x - .03f, p.PlaqueSize.y - .02f), .044f, Ink);
            e.Center = Origin + p.Position + Vector3.up * (p.Top + .1f);
            Exhibits.Add(e);
        }

        internal bool Contains(Vector3 p)
        {
            p -= Origin;
            return Mathf.Abs(p.x) < 7.5f && Mathf.Abs(p.z) < 6 && p.y > -2.5f && p.y < 4.6f;
        }

        internal Vector3 Arrival(int index)
        {
            for (int i = 0; i < 8; i++)
            {
                int n = (index + i) % 8;
                var p = Origin + new Vector3(n % 2 == 0 ? -1.53f : -.57f, .05f, 3.68f - n / 2 * 1.02f);
                if (Travel.Clear(p)) return p;
            }
            return Origin + new Vector3(-1.05f, .05f, 3.2f);
        }

        /// <summary>Puts every exhibit in the state the snapshot says, except the ones being unveiled.</summary>
        internal void Sync(Func<string, Entry> find, Func<Trophy, bool> installed)
        {
            bool sheets = ModConfig.Unveiling.Value;
            string lang = Lang.French ? "fr" : "en";
            bool relabel = lang != language;
            language = lang;
            foreach (var e in Exhibits)
            {
                var entry = find(e.Trophy.Id);
                bool won = entry != null && entry.Won && (entry.Shown || !sheets);
                e.Fresh = entry != null && entry.Won && !won;
                if (e.Start < 0 && !queue.Any(q => q.e == e) && e.Open != won) Set(e, won);
                string label = Label(e, entry, e.Open, installed(e.Trophy));
                if (label == e.Label && !relabel) continue;
                e.Label = label;
                e.Plaque.text = label;
                e.Plaque.color = e.Open ? Ink : Faded;
            }
        }

        static string Label(Exhibit e, Entry entry, bool open, bool installed)
        {
            string title = "<b>" + Lang.Name(e.Trophy.Id).ToUpperInvariant() + "</b>\n<size=74%>";
            string tag = installed ? "" : "\n<size=62%>" + Lang.T("MOD NOT INSTALLED", "MOD NON INSTALLÉ");
            if (e.Fresh) return title + Lang.T("to unveil", "à découvrir") + tag;
            if (!open || entry == null) return title + (installed ? Lang.T("not yet", "pas encore") : tag.Substring(1));
            string value = Lang.Value(entry), who = Lang.Who(entry);
            string line = value == "" ? who : who + "   " + value;
            return title + line + "\n<size=62%>" + (e.Trophy.Unit == Unit.Level || entry.Level <= 0 ? "" : Lang.T("level ", "niveau ") + entry.Level + "   ") + Lang.Date(entry.Date) + tag;
        }

        void Set(Exhibit e, bool open)
        {
            e.Open = open;
            e.Lit = open;
            e.Start = -1;
            if (e.Moving) { Object.Destroy(e.Moving); e.Moving = null; }
            e.Award.gameObject.SetActive(open);
            e.Sheet.sharedMesh = Cloth.Draped;
            e.Sheet.gameObject.SetActive(!open);
            e.Glow = 0;
        }

        /// <summary>Drops the sheets. Several at once fall one after the other: 1.2 s apart, 6 s at most in total.</summary>
        internal void Unveil(IEnumerable<string> ids, float delay)
        {
            var list = Exhibits.Where(e => ids.Contains(e.Trophy.Id) && (shame || e.Trophy.Section != Section.Shame)).ToList();
            float gap = list.Count > 1 ? Mathf.Min(1.2f, (6 - Cloth.Length) / (list.Count - 1)) : 0, at = Time.time + delay;
            foreach (var e in list)
            {
                Set(e, false);
                queue.Enqueue((e, at));
                at += gap;
            }
        }

        void Begin(Exhibit e)
        {
            e.Start = Time.time;
            e.Moving = Cloth.Moving();
            // Full size from the start: the cloth was draped with room for it.
            e.Award.gameObject.SetActive(true);
            e.Sheet.sharedMesh = e.Moving;
            e.Sheet.gameObject.SetActive(true);
            Sound.Play(Cue.Cloth, e.Center);
            Puff(e.Center);
        }

        void Puff(Vector3 at)
        {
            for (int i = 0; i < 9; i++)
            {
                var t = Model.Child(room, "Dust", at - Origin + UnityEngine.Random.insideUnitSphere * .22f);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = Model.Mesh("Speck");
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Dust;
                t.localScale = Vector3.one * UnityEngine.Random.Range(.01f, .024f);
                t.localRotation = UnityEngine.Random.rotation;
                var speed = UnityEngine.Random.insideUnitSphere * .8f;
                speed.y = Mathf.Abs(speed.y);
                dust.Add((t, speed, Time.time + UnityEngine.Random.Range(.5f, 1.1f)));
            }
        }

        /// <summary>Returns true when an exhibit just finished opening: its plaque has to be engraved.</summary>
        internal bool Tick(Vector3 eye)
        {
            bool changed = false, anyFresh = false;
            Way?.Tick();
            Show(Contains(eye));
            if (shame != ModConfig.WallOfShame.Value)
            {
                shame = ModConfig.WallOfShame.Value;
                foreach (var e in Exhibits)
                    if (e.Trophy.Section == Section.Shame) { e.Root.gameObject.SetActive(shame); e.Plaque.gameObject.SetActive(shame); }
            }
            while (queue.Count > 0 && Time.time >= queue.Peek().at) Begin(queue.Dequeue().e);
            foreach (var e in Exhibits)
            {
                if (e.Start >= 0)
                {
                    float t = Time.time - e.Start;
                    if (t >= Cloth.Bare && !e.Open)
                    {
                        spot.transform.position = e.Center + e.Root.forward * .55f + Vector3.up * .75f;
                        flash = 1;
                        e.Open = true;
                        e.Lit = true;
                        e.Glow = 1;
                        Sound.Play(Cue.Light, e.Center);
                        bool sad = e.Trophy.Section == Section.Shame || e.Trophy.Id == "party_pooper";
                        Sound.Play(sad ? Cue.Trombone : Cue.Fanfare, e.Center, sad ? .5f : .7f);
                        changed = true;
                    }
                    if (t >= Cloth.Length)
                    {
                        e.Start = -1;
                        e.Sheet.sharedMesh = Cloth.Fallen;
                        Object.Destroy(e.Moving);
                        e.Moving = null;
                    }
                    else if (shown) Cloth.Pose(e.Moving, t);
                }
                bool wanted = e.Fresh || e.Start >= 0 && !e.Open || queue.Any(q => q.e == e), allowed = shame || e.Trophy.Section != Section.Shame;
                if (wanted && allowed) anyFresh = true;
                if (wanted && e.Projector == null) e.Projector = new Spotlight(e.Root, e.Place.Top);
                e.Projector?.Tick(wanted, shown && allowed, eye);
                float cloth = .13f + .2f * (e.Projector?.Level ?? 0);
                if (e.Bright != cloth)
                {
                    e.Bright = cloth;
                    block.SetColor("_EmissionColor", new Color(cloth, cloth * .885f, cloth * .73f));
                    e.Cloth.SetPropertyBlock(block);
                }
                if (e.Glow > 0) e.Glow = Mathf.Max(0, e.Glow - Time.deltaTime * .55f);
                float shine = e.Start >= 0 && !e.Open ? .02f : e.Lit ? .34f + .6f * e.Glow : .13f;
                if (e.Shone != shine)
                {
                    e.Shone = shine;
                    block.SetColor("_EmissionColor", new Color(shine, shine * .87f, shine * .68f));
                    e.Shine.SetPropertyBlock(block);
                }
            }
            for (int i = dust.Count - 1; i >= 0; i--)
            {
                var d = dust[i];
                if (Time.time > d.until || !d.t) { if (d.t) Object.Destroy(d.t.gameObject); dust.RemoveAt(i); continue; }
                d.t.localPosition += d.speed * Time.deltaTime;
            }
            if (shown)
            {
                // The room steps back a little for the projectors.
                dim = Mathf.MoveTowards(dim, anyFresh ? 1 : 0, Time.deltaTime / 1.5f);
                for (int i = 0; i < 3; i++) lights[i].intensity = Bright[i] * (1 - .4f * dim);
                // The spotlight on the last unveiled trophy: bright at the click, gone six seconds later.
                if (flash > 0) { flash = Mathf.Max(0, flash - Time.deltaTime / 6); spot.intensity = 5 * Mathf.SmoothStep(0, 1, flash); }
                // A tired neon tube: mostly on, with short hiccups.
                float n = Mathf.PerlinNoise(Time.time * 7, .3f), slow = Mathf.PerlinNoise(Time.time * .37f, 4.2f);
                float on = SemiFunc.Photosensitivity() || slow < .62f || n < .52f ? 1 : .35f;
                tube.intensity = 1.7f * on;
                block.SetColor("_EmissionColor", Model.Cold * on);
                tubeMesh.SetPropertyBlock(block);
            }
            return changed;
        }

        void Show(bool on)
        {
            if (on == shown) return;
            shown = on;
            foreach (var r in room.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var l in lights) l.enabled = on;
        }

        internal Exhibit Aim(Vector3 eye, Vector3 forward)
        {
            Exhibit best = null;
            float score = .42f;
            foreach (var e in Exhibits)
            {
                if (!shame && e.Trophy.Section == Section.Shame) continue;
                var d = e.Center - eye;
                float along = Vector3.Dot(d, forward);
                if (along < .2f || d.magnitude > 3.4f) continue;
                float off = (d - forward * along).magnitude;
                if (off < score) { score = off; best = e; }
            }
            return best;
        }

        internal void Dispose()
        {
            foreach (var e in Exhibits) { if (e.Moving) Object.Destroy(e.Moving); e.Projector?.Dispose(); }
            Way?.Dispose();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
