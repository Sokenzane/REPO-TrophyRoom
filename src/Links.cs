using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace TrophyRoom
{
    /// <summary>
    /// Everything about the other Sokenzane mods. None of them is needed or changed: each link looks its mod up by name
    /// and gives up alone, with one log line, if that mod is missing or has changed.
    /// </summary>
    internal static class Links
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly List<Action> polls = new List<Action>();
        static bool ready;
        static float next;

        internal static bool Installed(string guid) => guid == null || Chainloader.PluginInfos.ContainsKey(guid);

        internal static void Start()
        {
            if (ready) return;
            ready = true;
            var h = new Harmony(Plugin.Guid + ".Links");
            Try(Catalog.Casino, a => CasinoLink.Set(a, h));
            Try(Catalog.Safes, a => SafeLink.Set(a, h));
            Try(Catalog.Lottery, LotteryLink.Set);
            Try(Catalog.Castle, a => CastleLink.Set(a, h));
            Try(Catalog.Vending, VendingLink.Set);
            Try(Catalog.Bait, BaitLink.Set);
            Try(Catalog.Pet, PetLink.Set);
            Try(Catalog.Cursed, CursedLink.Set);
            Try(Catalog.Taxman, a => TaxmanLink.Set(a, h));
            Try(Catalog.Market, a => MarketLink.Set(a, h));
        }

        static void Try(string guid, Action<Assembly> set)
        {
            if (!Chainloader.PluginInfos.TryGetValue(guid, out var info) || !info.Instance) return;
            try { set(info.Instance.GetType().Assembly); }
            catch (Exception e) { Plugin.Log.LogWarning($"{Lang.Mod(guid)} was not understood, its trophies are off: {e.Message}"); }
        }

        /// <summary>Counters without an event are looked at four times a second. Host only.</summary>
        internal static void Tick()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .25f;
            for (int i = polls.Count - 1; i >= 0; i--)
                try { polls[i](); }
                catch (Exception e) { Drop(e); polls.RemoveAt(i); }
        }

        internal static void NewLevel()
        {
            TaxmanLink.Count = 0;
            SafeLink.Spoiled.Clear();
        }

        internal static void NewRun() => CasinoLink.Streak.Clear();

        static void Drop(Exception e) => Plugin.Log.LogWarning("A link to another mod stopped working: " + e.Message);

        /// <summary>A patch on another mod must never break that mod.</summary>
        static void Guard(Action a)
        {
            if (!Manager.Host || !ModConfig.Enabled.Value) return;
            try { a(); }
            catch (Exception e) { Drop(e); }
        }

        static Type Class(Assembly a, string name) => a.GetType(name) ?? throw new MissingMemberException(name);
        static MethodInfo Method(Type t, string name, params Type[] args) =>
            t.GetMethod(name, Any, null, args, null) ?? throw new MissingMemberException(t.Name, name);
        static HarmonyMethod Mine(Type t, string name) => new HarmonyMethod(t.GetMethod(name, Any));

        /// <summary>A field or property, whichever it is.</summary>
        static Func<object, object> Member(Type t, string name)
        {
            for (var b = t; b != null; b = b.BaseType)
            {
                if (b.GetField(name, Any) is FieldInfo f) return f.GetValue;
                if (b.GetProperty(name, Any) is PropertyInfo p) return o => p.GetValue(o, null);
            }
            throw new MissingMemberException(t.Name, name);
        }

        static T Call<T>(Assembly a, string type, string name, params Type[] args) where T : Delegate =>
            (T)Delegate.CreateDelegate(typeof(T), Method(Class(a, type), name, args));

        // ---- Where the way in must not go ----

        /// <summary>Casino Heist's hatch and Black Market's vendor, when they are there.</summary>
        internal static List<Vector3> Neighbours()
        {
            var list = new List<Vector3>();
            try
            {
                if (CasinoLink.Hatch() is Vector3 hatch) list.Add(hatch);
                if (MarketLink.Vendor() is Vector3 vendor) list.Add(vendor);
            }
            catch (Exception e) { Drop(e); }
            return list;
        }

        internal static bool WaitForHatch
        {
            get { try { return CasinoLink.Active && CasinoLink.Hatch() == null; } catch { return false; } }
        }

        // ---- One class per mod ----

        static class CasinoLink
        {
            internal static readonly Streak Streak = new Streak(5);
            static readonly Dictionary<object, int> left = new Dictionary<object, int>();
            static Func<object, object> instance, visit, hatch, state, phase, seats, owner, bet, final, paid;
            internal static bool Active;

            internal static void Set(Assembly a, Harmony h)
            {
                Type casino = Class(a, "CasinoHeist.Casino"), game = Class(a, "CasinoHeist.Blackjack"), hand = Class(a, "CasinoHeist.Hand"), view = Class(a, "CasinoHeist.View");
                instance = Member(casino, "Instance"); visit = Member(casino, "Visit"); hatch = Member(Class(a, "CasinoHeist.Visit"), "Hatch");
                Active = true;
                state = Member(game, "State"); seats = Member(view, "Seats"); phase = Member(view, "Phase");
                owner = Member(hand, "Owner"); bet = Member(hand, "Bet"); final = Member(hand, "FinalBet"); paid = Member(hand, "Paid");
                h.Patch(Method(game, "Vacate", typeof(int)), prefix: Mine(typeof(CasinoLink), nameof(Leaving)));
                h.Patch(Method(game, "Pay"), postfix: Mine(typeof(CasinoLink), nameof(Settled)));
            }

            internal static Vector3? Hatch()
            {
                object c = Active ? instance(null) : null, v = c == null ? null : visit(c);
                return v == null ? (Vector3?)null : (Vector3)hatch(v);
            }

            // Leaving in the middle of a hand empties the seat before the hand is settled: remember who lost it.
            static void Leaving(object __instance, int index) => Guard(() =>
            {
                var view = state(__instance);
                if (Convert.ToInt32(phase(view)) == 0) return;      // still betting
                var hand = ((Array)seats(view)).GetValue(index);
                if ((int)bet(hand) > 0 && (int)owner(hand) != 0) left[hand] = (int)owner(hand);
            });

            static void Settled(object __instance) => Guard(() =>
            {
                foreach (object hand in (IEnumerable)seats(state(__instance)))
                {
                    int stake = (int)final(hand), who = (int)owner(hand);
                    if (stake <= 0 || (who == 0 && !left.TryGetValue(hand, out who))) continue;
                    long net = (long)(int)paid(hand) - stake;
                    var player = Watch.Avatar(who);
                    if (net < 0) Watch.Emit("bad_beat", player, -net * 1000d);
                    if (Streak.Result(who.ToString(), net)) Watch.Emit("house_loses", player);
                }
                left.Clear();
            });
        }

        static class SafeLink
        {
            internal static readonly HashSet<object> Spoiled = new HashSet<object>();
            static Func<object, object> cracker, open;

            internal static void Set(Assembly a, Harmony h)
            {
                Type manager = Class(a, "SafeCracking.SafeManager"), safe = Class(a, "SafeCracking.Safe");
                cracker = Member(safe, "Cracker");
                open = Member(safe, "Open");
                h.Patch(Method(manager, "Mistake", safe), prefix: Mine(typeof(SafeLink), nameof(Wrong)));
                h.Patch(Method(manager, "OpenSafe", safe), prefix: Mine(typeof(SafeLink), nameof(Opened)));
            }

            static void Wrong(object __0) => Guard(() => Spoiled.Add(__0));

            // No cracker: opened from the test menu.
            static void Opened(object __0) => Guard(() =>
            {
                int who = (int)cracker(__0);
                if (who != 0 && !(bool)open(__0) && !Spoiled.Contains(__0)) Watch.Emit("soft_touch", Watch.Avatar(who));
            });
        }

        static class LotteryLink
        {
            static int last;

            internal static void Set(Assembly a)
            {
                var count = Call<Func<int>>(a, "DeathLottery.DeathLotteryApi", "JackpotCount");
                var type = Class(a, "DeathLottery.Manager");
                Func<object, object> instance = Member(type, "Instance"), state = Member(type, "State"), actor = Member(Class(a, "DeathLottery.Snapshot"), "Actor");
                polls.Add(() =>
                {
                    int now = count();
                    if (now > last) Watch.Emit("jackpot", Watch.Avatar((int)actor(state(instance(null)))));
                    last = now;
                });
            }
        }

        static class CastleLink
        {
            static Func<object, object> removed;

            internal static void Set(Assembly a, Harmony h)
            {
                var castle = Class(a, "BouncyCastle.CastleItem");
                removed = Member(castle, "removed");
                h.Patch(Method(castle, "Empty", typeof(bool)), prefix: Mine(typeof(CastleLink), nameof(Burst)));
            }

            static void Burst(object __instance, bool burst) => Guard(() => { if (burst && !(bool)removed(__instance)) Watch.Emit("party_pooper", null); });
        }

        static class VendingLink
        {
            static int last;

            internal static void Set(Assembly a)
            {
                var count = Call<Func<int>>(a, "VendingMachines.VendingMachinesApi", "PurchaseCount");
                polls.Add(() =>
                {
                    int now = count();
                    for (int i = last; i < now && i < last + 10; i++) Watch.Emit("exact_change", null);
                    last = now;
                });
            }
        }

        static class PetLink
        {
            internal static void Set(Assembly a)
            {
                Count(Call<Func<int>>(a, "CompanyPet.CompanyPetApi", "get_Fetched"), "good_boy");
                Count(Call<Func<int>>(a, "CompanyPet.CompanyPetApi", "get_Bites"), "ate_the_quota");
                // Newer than the two others: an older version of the mod keeps those.
                try { Count(Call<Func<int>>(a, "CompanyPet.CompanyPetApi", "get_Starved"), "starved"); }
                catch (MissingMemberException) { Plugin.Log.LogInfo("This version of Company Pet can't lose its dog: one trophy stays off."); }
            }

            /// <summary>These counters start again at 0 in each level.</summary>
            static void Count(Func<int> read, string trophy)
            {
                int last = 0;
                polls.Add(() =>
                {
                    int now = read();
                    for (int i = last; i < now && i < last + 5; i++) Watch.Emit(trophy, null);
                    last = now;
                });
            }
        }

        static class BaitLink
        {
            internal static Func<GameObject, bool> Lured;
            internal static void Set(Assembly a) => Lured = Call<Func<GameObject, bool>>(a, "MonsterBait.MonsterBaitApi", "IsLured", typeof(GameObject));
        }

        static class CursedLink
        {
            internal static Func<GameObject, bool> Cursed;
            internal static void Set(Assembly a) => Cursed = Call<Func<GameObject, bool>>(a, "CursedValuables.CursedApi", "IsCursed", typeof(GameObject));
        }

        internal static bool Lured(GameObject monster)
        {
            try { return BaitLink.Lured != null && BaitLink.Lured(monster); }
            catch (Exception e) { Drop(e); BaitLink.Lured = null; return false; }
        }

        internal static bool Cursed(GameObject valuable)
        {
            try { return CursedLink.Cursed != null && CursedLink.Cursed(valuable); }
            catch (Exception e) { Drop(e); CursedLink.Cursed = null; return false; }
        }

        static class TaxmanLink
        {
            internal static int Count;
            static Func<object, object> status;

            internal static void Set(Assembly a, Harmony h)
            {
                var contract = Class(a, "TaxmanContracts.Contract");
                status = Member(contract, "Status");
                h.Patch(Method(Class(a, "TaxmanContracts.ContractManager"), "Complete", contract), prefix: Mine(typeof(TaxmanLink), nameof(Done)));
            }

            // Status 0: still active, so this call is the one that completes it.
            static void Done(object __0) => Guard(() =>
            {
                if (__0 != null && Convert.ToInt32(status(__0)) == 0 && ++Count == 3) Watch.Emit("overachiever", null);
            });
        }

        static class MarketLink
        {
            static Func<object, object> instance, active, position, deals;

            internal static void Set(Assembly a, Harmony h)
            {
                var manager = Class(a, "BlackMarket.MarketManager");
                instance = Member(manager, "Instance"); active = Member(manager, "Active"); position = Member(manager, "Position"); deals = Member(manager, "DealsThisLevel");
                var buy = Method(manager, "Buy", typeof(int), typeof(int), typeof(bool));
                h.Patch(buy, prefix: Mine(typeof(MarketLink), nameof(Before)), postfix: Mine(typeof(MarketLink), nameof(After)));
            }

            internal static Vector3? Vendor()
            {
                object m = instance?.Invoke(null);
                return m == null || !(bool)active(m) ? (Vector3?)null : (Vector3)position(m);
            }

            static void Before(object __instance, out int __state) => __state = (int)deals(__instance);
            static void After(object __instance, int actor, bool forced, int __state) => Guard(() =>
            {
                if (!forced && (int)deals(__instance) > __state) Watch.Emit("regular_customer", Watch.Avatar(actor));
            });
        }
    }
}
