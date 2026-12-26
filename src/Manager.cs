using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace TrophyRoom
{
    internal enum Preview { None, All, Nothing, Random, One }

    /// <summary>The save, the shop visit and the local player's trips to the room.</summary>
    internal sealed partial class Manager : MonoBehaviour, IOnEventCallback
    {
        internal static Manager Instance;
        internal static bool Host => GameManager.instance && SemiFunc.IsMasterClientOrSingleplayer();
        internal static bool Shop => RunManager.instance && GameManager.instance && SemiFunc.RunIsShop() && LevelGenerator.Instance && LevelGenerator.Instance.Generated &&
            ShopManager.instance && RoundDirector.instance && GameDirector.instance;

        SaveFile save;
        Snapshot state;
        Room room;
        RoundDirector session;
        bool listening, refresh, separate, used, moving, goingIn;
        internal bool Inside { get; private set; }
        float opened, retry, saveAt = -1, errorAt, fade, hello, sweep, blocked, reveal;
        int attempts, asked;
        internal const float Halfway = .22f;
        /// <summary>Clearing the trophies takes a much longer press than anything else.</summary>
        const float HoldTime = .55f, ClearTime = 2.5f;
        float held;

        internal SaveFile Save => save;
        internal Room View => room;
        internal Snapshot State => state;

        void Awake()
        {
            Instance = this;
            OpenSave();
        }

        void Start() => Links.Start();

        void OnDestroy()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
            SaveNow();
            room?.Dispose();
        }

        void OnApplicationQuit() => SaveNow();

        void Error(Exception e)
        {
            if (Time.unscaledTime < errorAt) return;
            errorAt = Time.unscaledTime + 5;
            Plugin.Log.LogWarning(e);
        }

        // ---- The save ----

        void OpenSave()
        {
            separate = ModConfig.SeparateRoom.Value;
            string name = "trophies";
            // profiles\<name>\BepInEx: the folder above BepInEx carries the profile's name.
            if (separate) name += "-" + SaveFile.FileName(Path.GetFileName(Path.GetDirectoryName(Paths.BepInExRootPath.TrimEnd(Path.DirectorySeparatorChar, '/'))));
            save = new SaveFile(Path.Combine(Application.persistentDataPath, "Sokenzane", "TrophyRoom"), name, m => Plugin.Log.LogInfo(m));
            save.Open();
            Plugin.Log.LogInfo($"{save.Data.Entries.Values.Count(e => e.Won)} trophies in {save.FilePath}");
        }

        internal void SaveNow()
        {
            saveAt = -1;
            if (save != null && !save.Flush()) saveAt = Time.unscaledTime + 5;
        }

        /// <summary>Writes a feat in this player's own save.</summary>
        void Keep(Feat f)
        {
            var change = save.Add(f);
            if (change == Change.None) return;
            if (saveAt < 0) saveAt = Time.unscaledTime + 2;
            if (Host && state != null) refresh = true;
            // One more cosmetic is no news.
            if (change < Change.Improved || change == Change.Improved && f.Id == "wardrobe") return;
            var e = save.Data.Find(f.Id);
            Plugin.Log.LogInfo($"{change}: {f.Id}, {(f.Player == "" ? "the crew" : f.Player)}, {f.Value}");
            if (ModConfig.Messages.Value) Display.Announce(e, change == Change.Won);
        }

        // ---- Every frame ----

        void Update()
        {
            try
            {
                Step();
                Music.Tick(room != null && Inside && Camera.main && room.Contains(Camera.main.transform.position), room != null && room.Busy);
            }
            catch (Exception e) { Error(e); }
        }

        void Step()
        {
            if (!listening && GameManager.instance) { PhotonNetwork.AddCallbackTarget(this); listening = true; }
            if (separate != ModConfig.SeparateRoom.Value) { SaveNow(); OpenSave(); refresh = state != null; }
            if (saveAt >= 0 && Time.unscaledTime >= saveAt) SaveNow();
            if (ModConfig.Enabled.Value) Watch.Tick();

            if (fade > 0)
            {
                fade = Mathf.Max(0, fade - Time.unscaledDeltaTime);
                if (moving && fade <= Halfway) Arrive();
            }
            if (!Shop || session != RoundDirector.instance)
            {
                if (session != null || state != null) Close();
                if (!Shop) return;
                session = RoundDirector.instance;
                opened = Time.time;
                // After the truck's shutter has opened.
                retry = Time.time + 4;
                attempts = asked = 0;
                hello = 0;
            }
            if (!ModConfig.Enabled.Value) { if (state != null) Close(); return; }
            if (!PlayerAvatar.instance || !PlayerController.instance) return;
            if (Host) HostStep();
            else if (state == null && asked < 12 && Time.time >= hello)
            {
                // No answer: the host doesn't have the mod. Stop asking.
                hello = Time.time + 1.5f + asked++;
                Send(Op.Hello, 0, true);
            }
            if (room == null) return;
            if (refresh)
            {
                refresh = false;
                if (Host) Publish();
                Show();
            }
            var cam = Camera.main;
            if (!cam) return;
            if (room.Tick(cam.transform.position)) Show();
            Display.Clear();
            if (Inside) Watchdog();
            if (!moving) Interact(cam.transform);
        }

        void HostStep()
        {
            if (state == null)
            {
                if (Time.time < retry || attempts >= 6 || (Links.WaitForHatch && Time.time < opened + 6)) return;
                Place(new Snapshot { Visit = Guid.NewGuid().GetHashCode() | 1 });
                return;
            }
            if (room == null || Time.time < sweep) return;
            sweep = Time.time + 1;
            bool anyone = false;
            foreach (var p in SemiFunc.PlayerGetAll()) if (p && !p.isDisabled && !p.deadSet && room.Contains(p.transform.position)) anyone = true;
            if (anyone)
            {
                used = true;
                // Nobody pulls the sheets here: new trophies are simply there.
                if (!ModConfig.Unveiling.Value && preview == Preview.None && Time.time >= reveal)
                {
                    var fresh = save.Data.Unseen.Select(e => e.Id).ToList();
                    if (fresh.Count > 0)
                    {
                        reveal = Time.time + 6.5f;
                        save.MarkShown(fresh);
                        if (saveAt < 0) saveAt = Time.unscaledTime + 2;
                        Send(Op.Unveil, fresh.ToArray());
                        Reveal(fresh);
                        refresh = true;
                    }
                }
            }
            Travel.ReturnObjects(room.Contains, Door, state.Yaw);
            // Something heavy was put down in front before anyone came: pick another wall.
            // Same if the wall itself is gone.
            bool backed = state.Sign || Placement.Backed(Door, state.Yaw);
            bool wrong = !backed ? !anyone : !used && !state.Open && !state.Sign && !Placement.Front(Door, state.Yaw, placed: true) && !SomeoneNear(Door);
            blocked = wrong ? blocked + 1 : 0;
            if (blocked >= (backed ? 6 : 2)) blocked = Place(state) ? 0 : -30;
        }

        static bool SomeoneNear(Vector3 p)
        {
            foreach (var a in SemiFunc.PlayerGetAll()) if (a && Vector3.Distance(a.transform.position, p) < 2.5f) return true;
            return false;
        }

        internal bool Place(Snapshot s)
        {
            attempts++;
            retry = Time.time + 3;
            if (!Placement.Pick(out var found, out bool sign))
            {
                Plugin.Log.LogWarning($"No free wall or floor for the trophy room's poster (attempt {attempts}).");
                return false;
            }
            s.X = found.Pos.x; s.Y = found.Pos.y; s.Z = found.Pos.z; s.Yaw = found.Yaw; s.Sign = sign; s.Open = false; s.Small = found.Small; s.Boards = found.Boards;
            s.Serial++;
            int mods = 0;
            for (int i = 0; i < Catalog.Mods.Length; i++) if (Links.Installed(Catalog.Mods[i])) mods |= 1 << i;
            s.Mods = mods;
            state = s;
            Rebuild();
            refresh = true;
            Plugin.Log.LogInfo($"Trophy room {(sign ? "sign" : "poster")} at {found.Pos}{(sign ? "" : " on " + found.Matter)}.");
            return true;
        }

        void Rebuild()
        {
            room?.Dispose();
            room = null;
            room = new Room(state);
        }

        void Close()
        {
            // The scene may already be gone: only walk back if this shop still exists.
            if (Inside && session && session == RoundDirector.instance && PlayerAvatar.instance && PlayerController.instance && !PlayerAvatar.instance.isDisabled)
                Travel.Warp(Travel.Outside(Door, state.Yaw), state.Yaw);
            room?.Dispose();
            room = null;
            state = null;
            session = null;
            Inside = moving = used = false;
            blocked = 0;
            preview = Preview.None;
            Alone = false;
            Display.Clear();
            SaveNow();
        }

        // ---- What the room shows ----

        Preview preview;
        readonly Dictionary<string, Entry> fake = new Dictionary<string, Entry>();
        internal Preview Preview => preview;

        /// <summary>Test menu: shows the room as someone without the other mods sees it.</summary>
        internal bool Alone;
        internal bool HasMod(Trophy t) => t.ModGuid == null || !Alone && (state.Mods >> Array.IndexOf(Catalog.Mods, t.ModGuid) & 1) == 1;

        internal Entry Find(string id)
        {
            if (preview != Preview.None) return fake.TryGetValue(id, out var f) ? f : null;
            return Host ? save.Data.Find(id) : state.Entries.FirstOrDefault(e => e.Id == id);
        }

        void Show() => room.Sync(Find, HasMod);

        void Reveal(List<string> ids)
        {
            foreach (string id in ids) if (Find(id) is Entry e) e.Shown = true;
            if (ModConfig.Unveiling.Value && preview == Preview.None && room.Contains(Camera.main ? Camera.main.transform.position : Vector3.zero)) room.Unveil(ids, 0);
            refresh = refresh || Host;
            Show();
        }

        /// <summary>Test menu: made-up trophies on this screen only. They never go near the save.</summary>
        internal void SetPreview(Preview kind, string one = null)
        {
            preview = kind;
            fake.Clear();
            var players = new[] { "Semibot", "Taxman", "Karl", "" };
            for (int i = 0; i < Catalog.All.Length; i++)
            {
                var t = Catalog.All[i];
                if (kind == Preview.None || kind == Preview.Nothing || kind == Preview.Random && UnityEngine.Random.value < .5f || kind == Preview.One && t.Id != one) continue;
                bool fresh = kind == Preview.One || kind == Preview.Random && UnityEngine.Random.value < .3f;
                fake[t.Id] = new Entry
                {
                    Id = t.Id, Won = true, Shown = !fresh, Player = players[i % 4], Level = 1 + i % 9, LevelName = "Preview", Date = DateTime.UtcNow.Ticks, Count = t.Goal + i % 3,
                    Value = t.Unit == Unit.Dollars ? 3500 * (i + 1) : t.Unit == Unit.Seconds ? 7.4 : t.Unit == Unit.Metres ? 12.5 : t.Unit == Unit.Level ? 9 : t.Unit == Unit.Cosmetics ? 42 : 6
                };
            }
            if (room == null) return;
            Show();
        }

        // ---- Starting over ----

        /// <summary>How many trophies the button would clear: this player's own, or the made-up ones of a preview.</summary>
        int Clearable => (preview != Preview.None ? fake.Values : save.Data.Entries.Values).Count(e => e.Won);

        /// <summary>
        /// The button by the exit clears the save of whoever presses it, never somebody else's. The room shows the host's trophies,
        /// so it empties for everybody when the host does it, and stays as it is when a guest does.
        /// </summary>
        void ClearTrophies()
        {
            room.Clear.Shut();
            if (preview != Preview.None) SetPreview(Preview.Nothing);
            else if (!save.Clear())
            {
                Display.Say(save.ReadOnly ? Lang.Warning(Notice.Newer) : Lang.T("The trophies couldn't be erased. Nothing was changed.", "Impossible d'effacer les trophées. Rien n'a changé."), 7);
                return;
            }
            else
            {
                saveAt = -1;
                refresh = true;
                Display.Say(Host ? Lang.T("All trophies erased", "Tous les trophées sont effacés")
                    : Lang.T("Your trophies are erased. This room still shows the host's.", "Tes trophées sont effacés. Cette salle montre toujours ceux de l'hôte."), 7);
            }
            Sound.Play(Cue.Trombone, room.Clear.Center, .6f);
        }

        // ---- Going in and out ----

        /// <summary>The way in: the foot of the wall under the poster, or of the floor sign.</summary>
        internal Vector3 Door => new Vector3(state.X, state.Y, state.Z);

        internal bool CanTravel
        {
            get
            {
                var a = PlayerAvatar.instance;
                return room != null && !moving && a && !a.deadSet && !a.isDisabled && !(a.tumble && a.tumble.isTumbling);
            }
        }

        internal bool Go(bool enter)
        {
            if (!CanTravel || enter == Inside) return false;
            Travel.Release();
            moving = true;
            goingIn = enter;
            fade = 2 * Halfway;
            if (enter) Sound.Play(room.Way == null ? Cue.Door : Cue.Crawl, Door + Vector3.up);
            else Sound.Play(Cue.Door, room.Origin + Room.Exit);
            return true;
        }

        void Arrive()
        {
            moving = false;
            if (room == null || !PlayerAvatar.instance || PlayerAvatar.instance.deadSet || PlayerAvatar.instance.isDisabled) return;
            if (goingIn) Travel.Warp(room.Arrival(Watch.Actor(PlayerAvatar.instance)), 180);
            else Travel.Warp(Travel.Outside(Door, state.Yaw), state.Yaw);
            Inside = goingIn;
            Sound.PlayFlat(goingIn && room.Way != null ? Cue.Crawl : Cue.Door, .35f);
            if (goingIn && state.Notice != Notice.None) Display.Say(Lang.Warning(state.Notice), 8);
        }

        void Watchdog()
        {
            var a = PlayerAvatar.instance;
            if (a.deadSet || a.isDisabled) { Inside = false; return; }
            if (moving) return;
            var p = a.transform.position;
            if (room.Contains(p) && p.y > room.Origin.y - 1.2f) return;
            // Another mod or the game moved us back to the shop: that's fine. Anywhere else, go back to the way in.
            Inside = false;
            if (p.y < Door.y - 15) Travel.Warp(Travel.Outside(Door, state.Yaw), state.Yaw);
        }

        void Interact(Transform eye)
        {
            var a = PlayerAvatar.instance;
            float before = held;
            held = 0;
            if (a.deadSet || a.isDisabled || Time.timeScale == 0 || Hud.MenuOpen || !SemiFunc.NoTextInputsActive() || DevCommand.MenuOpen) return;
            bool Aim(Vector3 at, float radius, float range)
            {
                var d = at - eye.position;
                float along = Vector3.Dot(d, eye.forward);
                return along > 0 && along < range && (d - along * eye.forward).sqrMagnitude < radius * radius;
            }
            // Holding only counts from a fresh press: the same key may still be down from the poster or from the way in.
            bool Hold(float time = HoldTime)
            {
                if (SemiFunc.InputDown(InputKey.Interact)) held = .0001f;
                else if (before > 0 && SemiFunc.InputHold(InputKey.Interact)) held = before + Time.deltaTime;
                Display.Hold = held / time;
                return held >= time;
            }
            if (!Inside)
            {
                var front = Quaternion.Euler(0, state.Yaw, 0) * Vector3.forward;
                bool facing = state.Sign ? Aim(Door + Vector3.up * .65f, .5f, 2.3f)
                    : Vector3.Dot(eye.position - Door, front) > 0 && (Aim(Door + Vector3.up * (state.Small ? 1.15f : 1.5f), .5f, 2.4f) || Aim(Door + Vector3.up * (state.Small ? .55f : .8f), .5f, 2.4f));
                if (!facing) return;
                if (room.Way != null && !room.Way.Open)
                {
                    Display.Prompt = Lang.T($"Tap {Hud.Interact} to peel the corner", $"Tapote {Hud.Interact} pour décoller le coin");
                    if (SemiFunc.InputDown(InputKey.Interact)) Peel();
                    return;
                }
                if (room.Way != null && !room.Way.Passable) return;
                if (!CanTravel) { Display.Prompt = Lang.T("Get up first", "Relève-toi d'abord"); return; }
                Display.Prompt = Lang.T($"Hold {Hud.Interact} to enter", $"Maintiens {Hud.Interact} pour entrer");
                Display.About = Lang.T("Trophy room", "Salle des trophées");
                if (Hold()) Go(true);
                return;
            }
            if (Aim(room.Clear.Center, .26f, 2.2f))
            {
                int count = Clearable;
                if (count == 0) Display.Prompt = Lang.T("No trophy to clear", "Aucun trophée à vider");
                else if (!room.Clear.Open)
                {
                    Display.Prompt = Lang.T($"Tap {Hud.Interact} to lift the guard", $"Tapote {Hud.Interact} pour soulever la grille");
                    Display.About = Lang.T("Clear all trophies", "Vider les trophées");
                    if (SemiFunc.InputDown(InputKey.Interact)) room.Clear.Lift();
                }
                else
                {
                    Display.Prompt = count == 1 ? Lang.T($"Hold {Hud.Interact} to erase your only trophy", $"Maintiens {Hud.Interact} pour effacer ton seul trophée")
                        : Lang.T($"Hold {Hud.Interact} to erase your {count} trophies", $"Maintiens {Hud.Interact} pour effacer tes {count} trophées");
                    Display.About = Host || preview != Preview.None ? Lang.T("You can't undo this", "C'est définitif") : Lang.T("Your collection only, not the host's", "Ta collection seulement, pas celle de l'hôte");
                    bool done = Hold(ClearTime);
                    room.Clear.Press(Mathf.Clamp01(held / ClearTime));
                    if (done) { held = 0; ClearTrophies(); }
                }
                return;
            }
            if (Aim(room.Origin + Room.Exit, .78f, 2.6f))
            {
                Display.Prompt = Lang.T($"Hold {Hud.Interact} to leave", $"Maintiens {Hud.Interact} pour sortir");
                if (Hold()) Go(false);
                return;
            }
            var exhibit = room.Aim(eye.position, eye.forward);
            if (exhibit != null && exhibit.Fresh && Time.time > exhibit.Asked + 2 && Vector3.Distance(eye.position, exhibit.Center) < 2.5f && Vector3.Dot(eye.position - exhibit.Center, exhibit.Root.forward) > .1f)
            {
                Display.Prompt = Lang.T($"Hold {Hud.Interact} to pull the sheet", $"Maintiens {Hud.Interact} pour retirer le drap");
                Display.About = Lang.Name(exhibit.Trophy.Id);
                if (!Hold()) return;
                exhibit.Asked = Time.time;
                held = 0;
                Uncover(exhibit.Trophy.Id);
                return;
            }
            Display.Exhibit = exhibit;
        }

        void LateUpdate()
        {
            try { Display.Draw(this, fade); }
            catch (Exception e) { Error(e); }
        }
    }
}
