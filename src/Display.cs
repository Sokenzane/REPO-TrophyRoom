using System.Collections.Generic;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>What the mod writes on the screen: the action, the trophy you look at, and the messages during a level.</summary>
    internal static class Display
    {
        internal static string Prompt = "", About;
        internal static float Hold;
        internal static Room.Exhibit Exhibit;

        static readonly Hud hud = new Hud();
        static readonly Queue<(string top, string line)> toasts = new Queue<(string, string)>();
        static (string top, string line) toast;
        static float toastAt = -100, sayUntil;
        static string say = "";
        const float Stay = 5;

        internal static void Clear()
        {
            Prompt = "";
            About = null;
            Hold = 0;
            Exhibit = null;
        }

        internal static void Announce(Entry e, bool won)
        {
            if (toasts.Count >= 6) return;
            string value = Lang.Value(e);
            string top = (won ? Lang.T("Trophy: ", "Trophée : ") : Lang.T("New record: ", "Nouveau record : ")) + "<color=#FFFB00>" + Lang.Name(e.Id) + "</color>";
            toasts.Enqueue((top, Hud.Plain(value == "" ? Lang.Who(e) : Lang.Who(e) + "   " + value)));
        }

        internal static void Say(string text, float seconds) { say = text; sayUntil = Time.unscaledTime + seconds; }

        internal static void Draw(Manager m, float fade)
        {
            hud.Begin(m.transform);
            if (!Hud.MenuOpen)
            {
                Toast();
                if (m.View != null && m.State != null)
                {
                    if (Prompt != "")
                    {
                        hud.Prompt(Prompt, About);
                        hud.Ring(Hold);
                    }
                    else if (Exhibit != null) Describe(m);
                    if (Time.unscaledTime < sayUntil && say != "") hud.Text(say, 0, 390, Hud.Small, Hud.Low);
                    if (m.Inside && m.Preview != Preview.None) hud.Text(Lang.T("Preview, nothing is saved", "Aperçu, rien n'est enregistré"), 0, 350, Hud.Small, Hud.Dim);
                }
            }
            if (fade > 0) hud.Veil(new Color(0, 0, 0, 1 - Mathf.Abs(Manager.Halfway - fade) / Manager.Halfway));
            hud.End();
        }

        static void Describe(Manager m)
        {
            var t = Exhibit.Trophy;
            var e = m.Find(t.Id);
            bool open = Exhibit.Open && e != null;
            string name = Lang.Name(t.Id), text = open ? Lang.Done(e) : Lang.Hint(t.Id), last;
            if (open)
            {
                string value = Lang.Value(e), level = e.LevelName == "" ? "" : e.LevelName + ", ";
                last = Lang.Who(e) + "   " + level + (e.Level > 0 ? Lang.T("level ", "niveau ") + e.Level + "   " : "") + Lang.Date(e.Date);
                if (value != "") name += "   <color=#FFFB00>" + Hud.Plain(value) + "</color>";
            }
            else if (Exhibit.Fresh)
            {
                text = Lang.T("New trophy", "Nouveau trophée");
                last = Lang.T("Stand in front of it to pull the sheet", "Mets-toi en face pour retirer le drap");
            }
            else last = t.Goal > 1 && e != null && t.Kind == Kind.Counter ? $"{Mathf.Min(e.Count, t.Goal)} / {t.Goal}" : Lang.T("Not yet", "Pas encore");
            float y = -190;
            hud.Text(name, 0, y, 32, Hud.Ink);
            hud.Text(Hud.Plain(text), 0, y -= 31, Hud.Small, Hud.Ink);
            hud.Text(Hud.Plain(last), 0, y -= 27, Hud.Note, Hud.Dim);
            if (!m.HasMod(t)) hud.Text(Lang.Mod(t.ModGuid) + Lang.T(" is not installed", " n'est pas installé"), 0, y - 27, Hud.Note, Hud.Low);
        }

        static void Toast()
        {
            float age = Time.unscaledTime - toastAt;
            if (age > Stay + .4f)
            {
                if (toasts.Count == 0 || !PlayerAvatar.instance) return;
                toast = toasts.Dequeue();
                toastAt = Time.unscaledTime;
                age = 0;
                Sound.PlayFlat(Cue.Message, .3f);
            }
            // Bottom right: the game keeps that corner free.
            float show = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(age / .3f, (Stay + .4f - age) / .4f)));
            float x = Hud.HalfWidth - 46 + 30 * (1 - show);
            Color Faded(Color c) { c.a = show; return c; }
            // A colour written in the text doesn't fade: leave it out while the line comes and goes.
            hud.Text(show < 1 ? toast.top.Replace("<color=#FFFB00>", "").Replace("</color>", "") : toast.top, x, -330, 30, Faded(Hud.Ink), Hud.Side.Right);
            hud.Text(toast.line, x, -360, Hud.Small, Faded(Hud.Dim), Hud.Side.Right);
        }
    }
}
