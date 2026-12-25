using System;
using System.Collections.Generic;
using static TrophyRoom.DevCommand;
using static TrophyRoom.Lang;

namespace TrophyRoom
{
    // The same commands, for the Dev Menu's F9 window. The three whole-room previews are one line there.
    internal sealed partial class DevMenu
    {
        int preview;

        internal IEnumerable<Dictionary<string, object>> Commands()
        {
            string Shop() => PlayerAvatar.instance && Manager.Instance && Manager.Instance.View != null ? null
                : T("Only in the shop, once the poster is up.", "Seulement au magasin, une fois l'affiche posée.");
            string Host() => Shop() ?? (Manager.Host && !Manager.Instance.Inside ? null : T("Host only, from the shop.", "Hôte seulement, depuis le magasin."));
            string Do(int row) { choice = row; return status = Run(); }
            Dictionary<string, object> Line(string id, string category, int row, string en, string fr, Func<string> blocked = null, Func<bool> on = null) =>
                Make(id, category, () => T(en, fr), () => Do(row), on: on, blocked: blocked ?? Shop);

            yield return Line("poster", Moves, 0, "Go to the poster", "Aller devant l'affiche");
            yield return Line("enter", Moves, 1, "Enter", "Entrer");
            yield return Line("leave", Moves, 2, "Leave", "Sortir");
            yield return Line("peel", Actions, 3, "Peel the poster", "Décoller l'affiche");
            yield return Line("back", Actions, 4, "Put the poster back", "Recoller l'affiche", Host);
            yield return Line("move", Draws, 5, "Move the poster", "Déplacer l'affiche", Host);
            yield return Make("preview", DevCommand.Display, () => T("Preview the trophies", "Aperçu des trophées"), () => Do(6 + preview),
                () => preview == 0 ? T("all won", "tout gagné") : preview == 1 ? T("none won", "rien gagné") : T("random", "au hasard"),
                step => preview = (preview + step + 3) % 3, null, Shop);
            yield return Make("new", DevCommand.Display, () => Label(9), () => Do(9), () => Name(Catalog.All[trophy].Id),
                step => trophy = (trophy + step + Catalog.All.Length) % Catalog.All.Length, null, Shop);
            yield return Line("alone", DevCommand.Display, 10, "Preview without the other mods", "Aperçu sans les autres mods", null, () => Manager.Instance && Manager.Instance.Alone);
            yield return Line("real", DevCommand.Display, 11, "Back to the real trophies", "Revenir aux vrais trophées");
        }
    }
}
