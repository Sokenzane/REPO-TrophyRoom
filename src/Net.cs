using System;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace TrophyRoom
{
    internal sealed partial class Manager
    {
        const byte Code = 174;
        const string Tag = "TrophyRoom/6";
        enum Op { Feat, Cause, Hello, Room, Unveil, Cosmetics, Peel }

        static bool Online => SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom;

        static void Send(Op op, object payload, bool host = false)
        {
            if (!Online) return;
            PhotonNetwork.RaiseEvent(Code, new object[] { Tag, (int)op, payload },
                new RaiseEventOptions { Receivers = host ? ReceiverGroup.MasterClient : ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        public void OnEvent(EventData e)
        {
            if (e.Code != Code || !(e.CustomData is object[] d) || d.Length != 3 || !(d[0] is string tag) || tag != Tag || !(d[1] is int code) ||
                !Online || e.Sender <= 0 || !ModConfig.Enabled.Value) return;
            try
            {
                var op = (Op)code;
                if (Host)
                {
                    if (op == Op.Hello && Shop && state != null) Publish();
                    else if (op == Op.Peel) Peel();
                    else if (op == Op.Unveil && Wire.UnpackIds(d[2]) is System.Collections.Generic.List<string> asked && asked.Count == 1) Unveil(asked[0]);
                    // Only about the sender's own death.
                    else if (op == Op.Cause && d[2] is float[] c && c.Length == 3 && c.All(x => !float.IsNaN(x) && x >= 0 && x < 1e6f) && c[0] <= (int)Cause.Monster)
                        Watch.CauseFrom(e.Sender, (Cause)(int)c[0], (int)c[1], Mathf.Min(c[2], 500));
                    // Only about the sender's own collection.
                    else if (op == Op.Cosmetics && d[2] is int[] own && own.Length == 2 && own[0] >= 0 && own[0] <= 100000) Watch.Collection(Watch.Avatar(e.Sender), own[0], own[1] == 1);
                    return;
                }
                if (e.Sender != PhotonNetwork.MasterClient?.ActorNumber) return;
                switch (op)
                {
                    case Op.Feat:
                        if (Wire.UnpackFeat(d[2], DateTime.UtcNow) is Feat f) Keep(f);
                        break;
                    case Op.Room:
                        if (Wire.UnpackRoom(d[2]) is Snapshot s && Shop) Accept(s);
                        break;
                    case Op.Unveil:
                        if (Wire.UnpackIds(d[2]) is System.Collections.Generic.List<string> ids && room != null) Reveal(ids);
                        break;
                }
            }
            catch (Exception ex) { Error(ex); }
        }

        /// <summary>The victim's machine, just before its death is announced.</summary>
        internal void ReportCause(Cause cause, int culprit, float height)
        {
            if (Host) Watch.CauseFrom(Watch.Actor(PlayerAvatar.instance), cause, culprit, height);
            else Send(Op.Cause, new[] { (int)cause, (float)culprit, height }, true);
        }

        /// <summary>Each player's machine: what this player has unlocked.</summary>
        internal void ReportCosmetics(int count, bool ultra)
        {
            if (Host) Watch.Collection(PlayerAvatar.instance, count, ultra);
            else Send(Op.Cosmetics, new[] { count, ultra ? 1 : 0 }, true);
        }

        /// <summary>Host: a feat. Everybody writes it in their own save.</summary>
        internal void Record(string id, string player, string steam, double value, int level, string levelName, string other)
        {
            var f = new Feat
            {
                Id = id, Player = Collection.Clean(player), Steam = Collection.Clean(steam), Value = value, Level = level,
                LevelName = Collection.Clean(levelName), Other = Collection.Clean(other), Uid = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0), Date = DateTime.UtcNow.Ticks
            };
            Keep(f);
            Send(Op.Feat, Wire.Pack(f));
        }

        /// <summary>Somebody pulled the poster's corner. The host decides, everybody sees it fall.</summary>
        internal void Peel()
        {
            if (state == null || room?.Way == null || room.Way.Open) return;
            if (!Host)
            {
                Send(Op.Peel, 0, true);
                return;
            }
            state.Open = true;
            room.Way.Peel();
            Publish();
        }

        /// <summary>The local player pulled a sheet. In the test menu's preview it only happens on this screen.</summary>
        void Uncover(string id)
        {
            if (preview != Preview.None)
            {
                if (Find(id) is Entry e) e.Shown = true;
                room.Unveil(new[] { id }, 0);
                Show();
            }
            else if (Host) Unveil(id);
            else Send(Op.Unveil, new[] { id }, true);
        }

        /// <summary>Host: a new trophy is uncovered, once, for everybody.</summary>
        void Unveil(string id)
        {
            if (state == null || room == null || !(save.Data.Find(id) is Entry e) || !e.Won || e.Shown) return;
            var one = new System.Collections.Generic.List<string> { id };
            save.MarkShown(one);
            if (saveAt < 0) saveAt = Time.unscaledTime + 2;
            Send(Op.Unveil, one.ToArray());
            Reveal(one);
            refresh = true;
        }

        /// <summary>Test menu, host: the poster is up again, for everybody.</summary>
        internal void PutBack()
        {
            state.Open = false;
            state.Serial++;
            Rebuild();
            refresh = true;
        }

        void Publish()
        {
            state.Serial = Mathf.Max(1, state.Serial);
            state.Notice = save.Notice;
            state.Entries.Clear();
            state.Entries.AddRange(Catalog.All.Select(t => save.Data.Find(t.Id)).Where(e => e != null));
            Send(Op.Room, Wire.Pack(state));
        }

        void Accept(Snapshot s)
        {
            if (state != null && state.Visit == s.Visit && state.Serial > s.Serial) return;
            bool moved = state == null || state.Visit != s.Visit || state.Serial != s.Serial;
            if (moved && Inside) return;    // the host never moves a way in once used; keep the one we came through
            state = s;
            if (moved) Rebuild();
            else if (s.Open) room?.Way?.Peel();
            refresh = true;
        }
    }
}
