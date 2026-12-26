using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static TrophyRoom.Lang;

namespace TrophyRoom
{
    internal sealed partial class DevMenu : MonoBehaviour
    {
        internal static DevMenu Instance;
        internal bool IsOpen;
        internal static readonly Color Accent = new Color(.8f, .84f, .92f);
        const int Count = 12;
        readonly DevPanel.Row[] rows = new DevPanel.Row[Count];
        readonly string[] info = new string[4];
        int choice, trophy;
        string status = "", raw;
        Key key;
        float refresh;

        void Awake() => Instance = this;

        static string Label(int i) => i switch
        {
            0 => T("Go to the poster", "Aller devant l'affiche"),
            1 => T("Enter", "Entrer"),
            2 => T("Leave", "Sortir"),
            3 => T("Peel the poster", "Décoller l'affiche"),
            4 => T("Put the poster back (host)", "Recoller l'affiche (hôte)"),
            5 => T("Move the poster (host)", "Déplacer l'affiche (hôte)"),
            6 => T("Preview: all won", "Aperçu : tout gagné"),
            7 => T("Preview: none won", "Aperçu : rien gagné"),
            8 => T("Preview: random", "Aperçu : au hasard"),
            9 => T("Preview as a new trophy", "Aperçu en nouveau trophée"),
            10 => T("Preview without the other mods", "Aperçu sans les autres mods"),
            _ => T("Back to the real trophies", "Revenir aux vrais trophées")
        };

        string Run()
        {
            var m = Manager.Instance;
            string shop = T("Only in the shop, once the poster is up.", "Seulement au magasin, une fois l'affiche posée.");
            if (m.View == null) return shop;
            switch (choice)
            {
                case 0:
                    if (m.Inside) return m.Go(false) ? Label(2) : T("Not now.", "Pas maintenant.");
                    if (!m.CanTravel) return T("Not now.", "Pas maintenant.");
                    Travel.Warp(Travel.Outside(m.Door, m.State.Yaw), m.State.Yaw + 180);
                    break;
                case 1: if (!m.Go(true)) return T("Not now.", "Pas maintenant."); break;
                case 2: if (!m.Go(false)) return T("Not now.", "Pas maintenant."); break;
                case 3:
                    if (m.View.Way == null) return T("There is only the floor sign here.", "Il n'y a que le panneau au sol ici.");
                    m.Peel();
                    break;
                case 4:
                    if (!Manager.Host || m.Inside) return T("Host only, from the shop.", "Hôte seulement, depuis le magasin.");
                    m.PutBack();
                    break;
                case 5:
                    if (!Manager.Host || m.Inside) return T("Host only, from the shop.", "Hôte seulement, depuis le magasin.");
                    if (!m.Place(m.State)) return T("No other free spot.", "Pas d'autre endroit libre.");
                    break;
                case 6: m.SetPreview(Preview.All); break;
                case 7: m.SetPreview(Preview.Nothing); break;
                case 8: m.SetPreview(Preview.Random); break;
                case 9: m.SetPreview(Preview.One, Catalog.All[trophy].Id); break;
                case 10: m.Alone = !m.Alone; m.SetPreview(m.Alone ? Preview.Nothing : Preview.None); break;
                default: m.Alone = false; m.SetPreview(Preview.None); break;
            }
            return Label(choice);
        }

        void Update()
        {
            if (!ModConfig.DevMenuEnabled.Value || !PlayerAvatar.instance) { IsOpen = false; return; }
            var kb = Keyboard.current;
            if (kb == null || !SemiFunc.NoTextInputsActive()) return;
            if (raw != ModConfig.DevMenuKey.Value) key = KeyChoices.Parse(raw = ModConfig.DevMenuKey.Value, Key.Pause);
            if (kb[key].wasPressedThisFrame) IsOpen = !IsOpen;
            if (!IsOpen) return;
            if (kb.upArrowKey.wasPressedThisFrame) choice = (choice + Count - 1) % Count;
            if (kb.downArrowKey.wasPressedThisFrame) choice = (choice + 1) % Count;
            if (choice == 9)
            {
                int n = Catalog.All.Length;
                if (kb.leftArrowKey.wasPressedThisFrame) trophy = (trophy + n - 1) % n;
                if (kb.rightArrowKey.wasPressedThisFrame) trophy = (trophy + 1) % n;
            }
            if (!kb.enterKey.wasPressedThisFrame && !kb.numpadEnterKey.wasPressedThisFrame) return;
            DevPanel.Remember(Title, Label(choice));
            try { status = Run(); }
            catch (System.Exception ex) { Plugin.Log.LogError(ex); status = ex.Message; }
        }

        void Facts()
        {
            var m = Manager.Instance;
            var data = m.Save.Data;
            info[0] = $"{T("Won", "Gagnés")} {data.Entries.Values.Count(e => e.Won)} / {Catalog.All.Length}   {T("to unveil", "à dévoiler")} {data.Unseen.Count()}   " +
                $"{T("monsters", "monstres")} {data.Find("hunter")?.Count ?? 0}   {T("purchases", "achats")} {data.Find("exact_change")?.Count ?? 0}   {T("deaths", "morts")} {data.Find("most_deaths")?.Count ?? 0}";
            info[1] = Watch.LevelTime < 0 ? "" : $"{T("This level", "Ce niveau")}   {Watch.LevelTime:0} s   {T("deaths", "morts")} {Watch.LevelDeaths}";
            info[2] = m.Save.FilePath;
            info[3] = Warning(m.Save.Notice);
        }

        internal System.Collections.Generic.IEnumerable<string> Info()
        {
            if (!Manager.Instance || Manager.Instance.Save == null) return null;
            Facts();
            return info;
        }

        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            var m = Manager.Instance;
            if (Time.unscaledTime >= refresh)
            {
                refresh = Time.unscaledTime + .25f;
                for (int i = 0; i < Count; i++) rows[i] = Label(i);
                rows[9] = DevPanel.Row.Choice(Label(9), Name(Catalog.All[trophy].Id));
                Facts();
            }
            DevPanel.Draw(Title, Accent, null, rows, choice, null, status, info,
                T("Up/Down choose   Left/Right trophy   Enter run", "Haut/Bas choisir   Gauche/Droite trophée   Entrée lancer"));
        }
    }
}
