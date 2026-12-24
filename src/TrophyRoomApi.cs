namespace TrophyRoom
{
    /// <summary>For other mods, through reflection. Names and signatures stay the same.</summary>
    public static class TrophyRoomApi
    {
        /// <summary>Goes up if a member changes meaning.</summary>
        public const int Version = 1;

        /// <summary>True when this player's mod is turned on.</summary>
        public static bool IsEnabled() => ModConfig.Enabled != null && ModConfig.Enabled.Value;

        /// <summary>
        /// Host only: something worth a trophy happened. steamId is the player who did it, or empty for the whole crew. Value is the
        /// record (dollars, metres, seconds) and is ignored by trophies without one. Unknown ids are ignored. Returns true if it was accepted.
        /// </summary>
        public static bool Report(string id, string steamId, float value)
        {
            var t = Catalog.Find(id);
            if (t == null || !IsEnabled() || !Manager.Host || !Manager.Instance || !RunManager.instance || !Catalog.Valid(t, value)) return false;
            PlayerAvatar who = null;
            if (!string.IsNullOrEmpty(steamId))
                foreach (var a in SemiFunc.PlayerGetAll()) if (a && a.steamID == steamId) who = a;
            Watch.Emit(id, who, value);
            return true;
        }
    }
}
