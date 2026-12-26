using System;
using System.Collections.Generic;
using System.Linq;

namespace TrophyRoom
{
    internal enum Kind { First, Counter, Most, Highest, Lowest }
    internal enum Section { Fame, Shame, Guest }
    internal enum Unit { None, Dollars, Metres, Seconds, Level, Times, Cosmetics }

    internal sealed class Trophy
    {
        public string Id, ModGuid;
        public Kind Kind;
        public Section Section;
        public Unit Unit;
        /// <summary>Times it must happen before the trophy is won, or the smallest record that counts.</summary>
        public int Goal = 1;
        /// <summary>A first that keeps counting afterwards, shown as "x3".</summary>
        public bool Repeats;
        /// <summary>Values above this are refused.</summary>
        public double Limit = 1e9;
    }

    /// <summary>The trophies. Ids go into players' saves: never rename or reuse one.</summary>
    internal static class Catalog
    {
        internal const string Casino = "Sokenzane.CasinoHeist", Safes = "Sokenzane.SafeCracking", Lottery = "Sokenzane.DeathLottery",
            Castle = "Sokenzane.BouncyCastle", Vending = "Sokenzane.VendingMachines", Bait = "Sokenzane.MonsterBait",
            Cursed = "Sokenzane.CursedValuables", Taxman = "Sokenzane.TaxmanContracts", Market = "Sokenzane.BlackMarket", Pet = "Sokenzane.CompanyPet";

        /// <summary>In the order of their alcoves: a new mod goes at the end, here and in tools/blender/gallery_paint.py.</summary>
        internal static readonly string[] Mods = { Casino, Safes, Lottery, Castle, Vending, Bait, Cursed, Taxman, Market, Pet };

        internal static readonly Trophy[] All =
        {
            new Trophy { Id = "first_blood", Kind = Kind.First },
            new Trophy { Id = "hunter", Kind = Kind.Counter, Goal = 25, Unit = Unit.Times },
            new Trophy { Id = "mint", Kind = Kind.Highest, Unit = Unit.Dollars },
            new Trophy { Id = "big_haul", Kind = Kind.Highest, Unit = Unit.Dollars },
            new Trophy { Id = "clean_shift", Kind = Kind.First, Repeats = true },
            new Trophy { Id = "deepest", Kind = Kind.Highest, Unit = Unit.Level, Limit = 1e6 },
            new Trophy { Id = "last_standing", Kind = Kind.First, Repeats = true },
            new Trophy { Id = "crown", Kind = Kind.First, Repeats = true },
            new Trophy { Id = "wardrobe", Kind = Kind.Highest, Goal = 25, Unit = Unit.Cosmetics, Limit = 1e5 },
            new Trophy { Id = "ultra_rare", Kind = Kind.First },

            new Trophy { Id = "expensive_oops", Section = Section.Shame, Kind = Kind.Highest, Unit = Unit.Dollars },
            new Trophy { Id = "most_deaths", Section = Section.Shame, Kind = Kind.Most, Goal = 5, Unit = Unit.Times },
            new Trophy { Id = "gravity", Section = Section.Shame, Kind = Kind.Highest, Unit = Unit.Metres, Limit = 500 },
            new Trophy { Id = "friendly_fire", Section = Section.Shame, Kind = Kind.First, Repeats = true },
            new Trophy { Id = "fast_exit", Section = Section.Shame, Kind = Kind.Lowest, Unit = Unit.Seconds, Limit = 120 },
            new Trophy { Id = "day_one", Section = Section.Shame, Kind = Kind.First, Repeats = true },
            new Trophy { Id = "bad_beat", Section = Section.Shame, Kind = Kind.Highest, Unit = Unit.Dollars, ModGuid = Casino },
            new Trophy { Id = "starved", Section = Section.Shame, Kind = Kind.First, Repeats = true, ModGuid = Pet },

            new Trophy { Id = "house_loses", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Casino },
            new Trophy { Id = "soft_touch", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Safes },
            new Trophy { Id = "jackpot", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Lottery },
            new Trophy { Id = "party_pooper", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Castle },
            new Trophy { Id = "exact_change", Section = Section.Guest, Kind = Kind.Counter, Goal = 10, Unit = Unit.Times, ModGuid = Vending },
            new Trophy { Id = "dinner_bell", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Bait },
            new Trophy { Id = "bad_idea", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Cursed },
            new Trophy { Id = "overachiever", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Taxman },
            new Trophy { Id = "regular_customer", Section = Section.Guest, Kind = Kind.First, ModGuid = Market },
            new Trophy { Id = "good_boy", Section = Section.Guest, Kind = Kind.Counter, Goal = 25, Unit = Unit.Times, ModGuid = Pet },
            new Trophy { Id = "ate_the_quota", Section = Section.Guest, Kind = Kind.First, Repeats = true, ModGuid = Pet },
        };

        static readonly Dictionary<string, Trophy> byId = All.ToDictionary(t => t.Id, StringComparer.Ordinal);

        internal static Trophy Find(string id) => id != null && byId.TryGetValue(id, out var t) ? t : null;

        internal static bool Valid(Trophy t, double value) => !double.IsNaN(value) && value >= (t.Kind == Kind.Highest && t.Goal > 1 ? t.Goal : 0) && value <= t.Limit;
    }
}
