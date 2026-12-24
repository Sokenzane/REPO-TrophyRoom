using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TrophyRoom
{
    [BepInPlugin(Guid, "TrophyRoom", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "Sokenzane.TrophyRoom", Version = "1.0.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Lang.Bind(Config, "1. General");
            ModConfig.Bind(Config);
            Lang.LocalizeConfig(Config);
            var go = new GameObject("TrophyRoom.Runtime") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Manager>();
            go.AddComponent<DevMenu>();
            Watch.Patch(new Harmony(Guid));
            Log.LogInfo("Trophy Room " + Version + " loaded.");
        }
    }

    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled, Messages, Unveiling, SeparateRoom, WallOfShame, DevMenuEnabled;
        internal static ConfigEntry<float> Volume, MusicVolume;
        internal static ConfigEntry<string> DevMenuKey;

        internal static void Bind(ConfigFile file)
        {
            const string General = "1. General", Room = "2. Room", Dev = "3. Developer";
            ConfigEntry<T> Option<T>(string section, string key, T value, string en, string label, string fr, AcceptableValueBase range = null)
            {
                Lang.Register(section, key, label, fr);
                return file.Bind(section, key, value, new ConfigDescription(en, range));
            }
            Enabled = Option(General, "Enabled", true, "Record trophies and put the poster up in the shop. The host's choice decides for the poster.",
                "Activé", "Enregistre les trophées et colle l'affiche dans le magasin. Pour l'affiche, c'est le choix de l'hôte qui compte.");
            Messages = Option(General, "Messages", true, "Short message on your screen when a trophy is won or a record is beaten.",
                "Messages", "Petit message sur ton écran quand un trophée est gagné ou un record battu.");
            Volume = Option(General, "Volume", .6f, "Volume of the mod's sounds on your side. Zero mutes them.",
                "Volume", "Volume des sons du mod chez toi. Mets 0 pour les couper.", new AcceptableValueRange<float>(0, 1));
            MusicVolume = Option(General, "MusicVolume", .35f, "Volume of the music in the trophy room, on your side. Zero turns it off.",
                "Musique", "Volume de la musique dans la salle des trophées, chez toi. Mets 0 pour la couper.", new AcceptableValueRange<float>(0, 1));
            SeparateRoom = Option(Room, "SeparateRoomPerProfile", false,
                "Off: one collection for all your modpacks. On: this mod manager profile gets its own. Switching never deletes or mixes anything.",
                "Une salle par profil", "Non : une seule collection pour tous tes modpacks. Oui : ce profil a la sienne. Changer ce réglage n'efface et ne mélange rien.");
            WallOfShame = Option(Room, "WallOfShame", true, "Show the wall of shame. When off, its entries are still recorded. Your own view only.",
                "Mur de la honte", "Affiche le mur de la honte. Désactivé, il continue d'être rempli. Ne change que ton écran.");
            Unveiling = Option(Room, "UnveilingAnimation", true, "New trophies wait under a sheet and a spotlight until somebody pulls the sheet. When off, they are simply there.",
                "Dévoilement", "Les nouveaux trophées attendent sous un drap et un projecteur que quelqu'un retire le drap. Désactivé, ils sont simplement là.");
            DevMenuEnabled = Option(Dev, "DevMenuEnabled", false, "Enable the test menu.", "Menu de test", "Active le menu de test.");
            Lang.Register(Dev, "DevMenuKey", "Raccourci", "Touche du menu de test. Aussi accessible via le menu F9.");
            DevMenuKey = file.Bind(Dev, "DevMenuKey", "Pause", KeyChoices.Describe("Test menu shortcut. Also available in the F9 hub."));
        }
    }
}
