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
        internal static readonly Vector3 Exit = new Vector3(0, 1.15f, 5.74f);
        const float Bright = 2.2f, Corridor = 1.5f, Cold = 1.7f, Near = 13;
        static readonly Color Gold = new Color(1, .74f, .3f), Ink = new Color(.1f, .062f, .028f), Faded = new Color(.23f, .165f, .09f);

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
            /// <summary>Its mod isn't there and nobody has won it: only a dark shape.</summary>
            public bool Shadow;
            public string Label;
            public Vector3 Center;
        }

        /// <summary>The corner of one mod in the gallery.</summary>
        sealed class Alcove
        {
            public string Guid;
            public Vector3 At;
            public readonly List<Renderer> Walls = new List<Renderer>();
            public Board Board;
            public Light Light;
            /// <summary>In front of the arch, on only while a trophy waits behind it: it lights that stretch of the corridor.</summary>
            public Light Beckon;
            /// <summary>1 while it calls or a sheet is falling in it, down to 0 with the house lights.</summary>
            public float Live;
            public GameObject Rope;
            public TextMeshPro Text;
            public float Power;
            public bool? Lit;
        }

        /// <summary>A painted sign and its small lamp. It calls when something waits behind it.</summary>
        sealed class Board
        {
            public Renderer Face, Lamp;
            public float Call;
        }

        static readonly Dictionary<string, Color> Accent = new Dictionary<string, Color>
        {
            [Catalog.Casino] = new Color(.18f, .75f, .44f), [Catalog.Safes] = new Color(1, .55f, .18f), [Catalog.Lottery] = new Color(.95f, .85f, .7f), [Catalog.Castle] = new Color(.35f, .6f, 1),
            [Catalog.Vending] = new Color(1, .32f, .26f), [Catalog.Bait] = new Color(1, .35f, .65f), [Catalog.Cursed] = new Color(.66f, .46f, 1), [Catalog.Taxman] = new Color(1, .78f, .2f),
            [Catalog.Market] = new Color(1, .28f, .28f), [Catalog.Pet] = new Color(.32f, .9f, .7f)
        };

        internal readonly List<Exhibit> Exhibits = new List<Exhibit>();
        internal readonly Vector3 Origin;
        readonly Transform root, room, door;
        /// <summary>The poster and its hole. Null when there was only room for the floor sign.</summary>
        internal readonly Entrance Way;
        internal readonly ClearButton Clear;
        readonly List<Light> lights = new List<Light>(), halls = new List<Light>(), walks = new List<Light>(), tubes = new List<Light>();
        readonly List<Alcove> alcoves = new List<Alcove>();
        readonly Board shameBoard, endBoard;
        readonly Light shameBeckon;
        readonly GameObject shut;
        readonly Vector3 shameDoor;
        readonly Light spot;
        Guide guide;
        string guided = "";
        /// <summary>The corners where something waits, in the order one meets them from the door.</summary>
        readonly List<string> turns = new List<string>();
        int waiting;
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
            foreach (string part in new[] { "Room", "RoomShame", "Corridor" }) Model.Draw(room, part, Model.Walls);
            foreach (string part in new[] { "PaperShame", "PaperEnd" }) Model.Draw(room, part, Model.Paper);
            Model.Draw(room, "Exit", Model.Prop);
            Model.Draw(room, "Lamps", Model.Lamp);
            tubeMesh = Model.Draw(room, "ShameTube", Model.Tube).GetComponent<Renderer>();
            shameBoard = Sign("Shame");
            endBoard = Sign("End");
            var warm = new Color(1, .76f, .5f);
            foreach (var p in Model.Layout)
                switch (p.Kind)
                {
                    case "solid": Model.Solid(room, p.At, p.Size); break;
                    case "lamp":
                        bool cold = p.Name == "tube", hall = p.Name == "hall";
                        var l = Lamp(room, p.At, hall ? Bright : cold ? Cold : Corridor, hall ? 9 : cold ? 5 : 6, cold ? new Color(.72f, .88f, .94f) : warm);
                        (hall ? halls : cold ? tubes : walks).Add(l);
                        break;
                    case "clear": Clear = new ClearButton(room, p.At, p.Size.x); break;
                    case "alcove": alcoves.Add(Open(p, alcoves.Count)); break;
                    case "shut":
                        shameDoor = p.At;
                        shut = Model.Child(room, "Shut").gameObject;
                        Model.Draw(shut.transform, "ShameShut", Model.Prop);
                        Model.Solid(shut.transform, p.At, p.Size);
                        shut.SetActive(false);
                        break;
                }
            shameBeckon = Beckon(shameDoor + new Vector3(.9f, .9f, 0));
            lights.AddRange(halls);
            lights.AddRange(walks);
            lights.AddRange(tubes);
            spot = Lamp(room, Vector3.zero, 0, 2.6f, new Color(1, .86f, .62f));
            spot.renderMode = LightRenderMode.ForcePixel;
            lights.Add(spot);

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

        Light Beckon(Vector3 at)
        {
            var l = Lamp(room, at, 0, 4.2f, Gold);
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;
            return l;
        }

        Board Sign(string end) => new Board
        {
            Face = Model.Draw(room, "Sign" + end, Model.Paper).GetComponent<Renderer>(),
            Lamp = Model.Draw(room, "SignLamp" + end, Model.Lamp).GetComponent<Renderer>()
        };

        void Light(Board b, float face, float lamp)
        {
            block.Clear();
            block.SetColor("_EmissionColor", new Color(face, face * .95f, face * .86f));
            b.Face.SetPropertyBlock(block);
            block.SetColor("_EmissionColor", new Color(lamp, lamp * .8f, lamp * .5f));
            b.Lamp.SetPropertyBlock(block);
        }

        Alcove Open(Part p, int index)
        {
            string guid = Catalog.Mods[index];
            var a = new Alcove { Guid = guid, At = p.At, Board = Sign(index.ToString()) };
            a.Walls.Add(Model.Draw(room, "Alcove" + index, Model.Walls).GetComponent<Renderer>());
            a.Walls.Add(Model.Draw(room, "Paper" + index, Model.Paper).GetComponent<Renderer>());
            a.Light = Lamp(room, p.At, 0, 3, Color.white);
            a.Light.renderMode = LightRenderMode.ForcePixel;
            a.Beckon = Beckon(p.At + new Vector3(-Mathf.Sign(p.At.x) * .75f, 2.05f, 0));
            var front = Quaternion.Euler(0, p.Size.x, 0) * Vector3.forward;
            var rope = Model.Child(room, "Rope", p.At + front * -.22f);
            rope.localRotation = Quaternion.Euler(0, p.Size.x, 0);
            Model.Draw(rope, "Rope", Model.Prop);
            Model.Solid(rope, new Vector3(0, .5f, 0), new Vector3(p.Size.y, 1, .16f));
            a.Text = Model.Text(rope, new Vector3(0, .5f, .023f), Vector3.forward, new Vector2(.88f, .21f), .05f, Ink);
            a.Rope = rope.gameObject;
            return a;
        }

        /// <summary>The mod is there, or something from it was won: lights on. Otherwise a rope, and only shapes behind it.</summary>
        void Set(Alcove a, bool lit)
        {
            if (a.Lit == lit) return;
            a.Lit = lit;
            a.Rope.SetActive(!lit);
            var inwards = new Vector3(Mathf.Sign(a.At.x), 0, 0);
            var accent = Accent[a.Guid];
            a.Light.transform.localPosition = a.At + (lit ? inwards * .95f + Vector3.up * 2.5f : inwards * 2.25f + Vector3.up * 1.15f);
            a.Light.color = lit ? Color.Lerp(new Color(1, .86f, .68f), accent, .22f) : Color.Lerp(Color.white, accent, .5f);
            a.Power = lit ? 1.9f : .85f;
            a.Light.range = lit ? 3.6f : 1.7f;
            Paint(a, 0);
            a.Board.Call = -10;
        }

        /// <summary>The walls of an alcove. One that calls keeps its colours while the rest of the room goes dark, and swells with the light.</summary>
        void Paint(Alcove a, float swell)
        {
            block.Clear();
            if (a.Lit != true)
            {
                block.SetColor("_Color", new Color(.42f, .42f, .46f));
                block.SetColor("_EmissionColor", new Color(.05f, .048f, .05f));
            }
            else if (a.Live > 0)
            {
                var (tone, glow) = Model.HouseWalls(dim);
                block.SetColor("_Color", Color.Lerp(tone, Color.white, a.Live));
                block.SetColor("_EmissionColor", Color.Lerp(glow, Model.WallGlow * (1 + 1.3f * swell), a.Live));
            }
            foreach (var r in a.Walls) r.SetPropertyBlock(block);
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
            return p.x > -11.9f && p.x < 5.5f && p.z > -24.4f && p.z < 6.8f && p.y > -2.5f && p.y < 4.6f;
        }

        internal Vector3 Arrival(int index)
        {
            for (int i = 0; i < 8; i++)
            {
                int n = (index + i) % 8;
                var p = Origin + new Vector3(n % 2 == 0 ? -.55f : .55f, .05f, 4.5f - n / 2);
                if (Travel.Clear(p)) return p;
            }
            return Origin + new Vector3(0, .05f, 4);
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
                bool shadow = !(entry != null && entry.Won) && !installed(e.Trophy);
                if (e.Start < 0 && !queue.Any(q => q.e == e) && (e.Open != won || e.Shadow != shadow)) { e.Shadow = shadow; Set(e, won); }
                string label = Label(e, entry, e.Open, installed(e.Trophy));
                if (label == e.Label && !relabel) continue;
                e.Label = label;
                e.Plaque.text = label;
                e.Plaque.color = e.Open ? Ink : Faded;
            }
            foreach (var a in alcoves)
            {
                Set(a, Exhibits.Any(e => e.Trophy.ModGuid == a.Guid && e.Trophy.Section == Section.Guest && !e.Shadow));
                a.Text.text = "<size=62%>" + Lang.T("UNLOCKED WITH", "À DÉBLOQUER AVEC") + "</size>\n<b>" + Lang.Mod(a.Guid).ToUpperInvariant() + "</b>";
            }
        }

        static string Label(Exhibit e, Entry entry, bool open, bool installed)
        {
            string title = "<b>" + Lang.Name(e.Trophy.Id).ToUpperInvariant() + "</b>\n<size=74%>";
            if (e.Fresh) return title + Lang.T("to unveil", "à découvrir");
            if (e.Shadow) return title + Lang.T("unlocked with ", "à débloquer avec ") + "\n" + Lang.Mod(e.Trophy.ModGuid);
            string tag = installed ? "" : "\n<size=62%>" + Lang.T("MOD NOT INSTALLED", "MOD NON INSTALLÉ");
            if (!open || entry == null) return title + Lang.T("not yet", "pas encore");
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
            e.Award.gameObject.SetActive(open || e.Shadow);
            e.Shone = -1;
            e.Sheet.sharedMesh = Cloth.Draped;
            e.Sheet.gameObject.SetActive(!open && !e.Shadow);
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
            Way?.Tick(waiting);
            Show(Contains(eye));
            Clear.Tick(eye, shown);
            waiting = 0;
            if (shame != ModConfig.WallOfShame.Value)
            {
                shame = ModConfig.WallOfShame.Value;
                foreach (var e in Exhibits)
                    if (e.Trophy.Section == Section.Shame) { e.Root.gameObject.SetActive(shame); e.Plaque.gameObject.SetActive(shame); }
                shut.SetActive(!shame);
                foreach (var r in shut.GetComponentsInChildren<Renderer>(true)) r.enabled = shown;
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
                if (e.Fresh && allowed) waiting++;
                if (wanted && e.Projector == null) e.Projector = new Spotlight(e.Root, e.Place.Top, e.Trophy.Section == Section.Fame ? 3.8f : e.Trophy.Section == Section.Shame ? 3.3f : 3);
                e.Projector?.Tick(wanted, shown && allowed, eye, e.Fresh ? Pulse(Corner(e)) : 1);
                // What isn't new steps back while something waits.
                float back = 1 - .55f * dim * (wanted ? 0 : 1 - e.Glow);
                float cloth = .13f * back + .2f * (e.Projector?.Level ?? 0);
                if (e.Bright != cloth)
                {
                    e.Bright = cloth;
                    block.Clear();
                    block.SetColor("_EmissionColor", new Color(cloth, cloth * .885f, cloth * .73f));
                    e.Cloth.SetPropertyBlock(block);
                }
                if (e.Glow > 0) e.Glow = Mathf.Max(0, e.Glow - Time.deltaTime * .55f);
                float shine = e.Shadow ? 0 : e.Start >= 0 && !e.Open ? .02f : e.Lit ? (.34f + .6f * e.Glow) * back : .13f * back;
                if (e.Shone != shine)
                {
                    e.Shone = shine;
                    block.Clear();
                    if (e.Shadow) block.SetColor("_Color", new Color(.012f, .012f, .016f));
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
                // As long as a trophy waits, the house lights go down, as in a theatre. Only what is new stays lit.
                dim = Mathf.MoveTowards(dim, anyFresh ? 1 : 0, Time.deltaTime / 1.5f);
                foreach (var l in halls) l.intensity = Bright * (1 - .72f * dim);
                foreach (var l in walks) l.intensity = Corridor * (1 - .78f * dim);
                Model.House(dim);
                Lead();
                Call(eye);
                // The spotlight on the last unveiled trophy: bright at the click, gone six seconds later.
                if (flash > 0) { flash = Mathf.Max(0, flash - Time.deltaTime / 6); spot.intensity = 5 * Mathf.SmoothStep(0, 1, flash); }
                // A tired neon tube: mostly on, with short hiccups.
                float n = Mathf.PerlinNoise(Time.time * 7, .3f), slow = Mathf.PerlinNoise(Time.time * .37f, 4.2f);
                float on = SemiFunc.Photosensitivity() || slow < .62f || n < .52f ? 1 : .35f;
                foreach (var l in tubes) l.intensity = Cold * on * (1 - .55f * dim);
                block.Clear();
                block.SetColor("_EmissionColor", Model.Cold * on);
                tubeMesh.SetPropertyBlock(block);
            }
            return changed;
        }

        /// <summary>The sign over a waiting trophy breathes. The alcoves far away keep their lamp off.</summary>
        void Call(Vector3 eye)
        {
            foreach (var a in alcoves)
            {
                bool call = turns.Contains(a.Guid);
                float pulse = Pulse(a.Guid);
                bool live = call || Exhibits.Any(e => e.Trophy.ModGuid == a.Guid && e.Trophy.Section == Section.Guest && (e.Start >= 0 || e.Glow > 0));
                bool was = a.Live > 0;
                a.Live = Mathf.MoveTowards(a.Live, live ? 1 : 0, Time.deltaTime / 1.2f);
                // One that calls can be seen from the other end of the corridor.
                float seen = Mathf.Max(a.Live, Mathf.Clamp01((Near - (Origin + a.At - eye).magnitude) / 3));
                a.Light.enabled = seen > 0;
                a.Light.intensity = a.Power * seen * Mathf.Lerp(1 - .65f * dim, 1 + .9f * pulse, a.Live);
                Shine(a.Beckon, call, pulse);
                if (was || a.Live > 0) Paint(a, pulse);
                Blink(a.Board, call, a.Lit == true, pulse);
            }
            bool sad = turns.Contains(ShameCorner);
            float swell = Pulse(ShameCorner);
            Shine(shameBeckon, sad, swell);
            Blink(shameBoard, sad, true, swell);
            Blink(endBoard, false, true, 0);
        }

        const string ShameCorner = "shame", HallCorner = "hall";

        static string Corner(Exhibit e) => e.Trophy.Section == Section.Guest ? e.Trophy.ModGuid : e.Trophy.Section == Section.Shame ? ShameCorner : HallCorner;

        /// <summary>
        /// The corners that wait light up in turn, like a wave from the door. Between two turns they stay lit, only softer.
        /// The game's own setting against flashes makes it a slow swell.
        /// </summary>
        float Pulse(string corner)
        {
            int rank = turns.IndexOf(corner);
            if (rank < 0) return 0;
            return SemiFunc.Photosensitivity() ? .5f + .2f * Mathf.Sin(Time.time * 1.6f - rank) : .16f + .84f * Trail.Turn(Time.time, rank, turns.Count);
        }

        static void Shine(Light l, bool on, float pulse)
        {
            l.enabled = on;
            l.intensity = 3.4f * pulse;
        }

        void Blink(Board b, bool call, bool lit, float pulse)
        {
            float level = call ? 1 + pulse : (lit ? 0 : -5) - dim;
            if (b.Call == level) return;
            b.Call = level;
            float back = 1 - .72f * dim;
            if (call) Light(b, .08f + .92f * pulse, .06f + .94f * pulse);
            else Light(b, (lit ? .45f : .2f) * back, (lit ? .8f : .15f) * back);
        }

        /// <summary>The lights in the floor lead to one trophy at a time: the first one still waiting on the way in. Then to the next.</summary>
        void Lead()
        {
            var fresh = Exhibits.Where(e => e.Fresh && (shame || e.Trophy.Section != Section.Shame)).ToList();
            string now = string.Join(",", fresh.Select(e => e.Trophy.Id));
            if (now != guided)
            {
                guided = now;
                turns.Clear();
                if (now == "") guide?.Stop();
                else
                {
                    var ways = fresh.Select(e => (corner: Corner(e), path: Trail.Path(e.Place.Position, e.Place.Forward, e.Trophy.Section, shameDoor))).OrderBy(w => Trail.Length(w.path)).ToList();
                    foreach (var w in ways) if (!turns.Contains(w.corner)) turns.Add(w.corner);
                    bool lit = guide != null;
                    guide?.Dispose();
                    guide = new Guide(room, new[] { ways[0].path }, lit);
                }
            }
            if (guide == null) return;
            guide.Tick(shown);
            if (!guide.Off) return;
            guide.Dispose();
            guide = null;
        }

        void Show(bool on)
        {
            if (on == shown) return;
            shown = on;
            foreach (var r in room.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var l in lights) l.enabled = on;
            if (!on) { foreach (var a in alcoves) a.Light.enabled = a.Beckon.enabled = false; shameBeckon.enabled = false; }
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
