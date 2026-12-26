using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace TrophyRoom
{
    internal enum Cause { Unknown, Fall, Pit, Teammate, Monster }

    /// <summary>
    /// Notices the feats in the game itself. Everything is decided on the host, except the cause of a death: only the
    /// victim's own machine knows it, and tells the host just before the death itself.
    /// </summary>
    internal static class Watch
    {
        internal static void Patch(Harmony h)
        {
            // One by one: a game update that renames a method must not switch the others off.
            foreach (var t in new[] { typeof(MonsterDeath), typeof(MonsterHitByWeapon), typeof(MonsterHitByObject), typeof(PlayerHit), typeof(PlayerCrash), typeof(PlayerRammed),
                typeof(CrashSource), typeof(PlayerDies), typeof(PlayerDead), typeof(ExtractAll), typeof(ExtractOne), typeof(Broken), typeof(Crown), typeof(LevelEnds) })
                try { h.CreateClassProcessor(t).Patch(); }
                catch (Exception e) { Plugin.Log.LogError($"The game changed, {t.Name} is off: {e.Message}"); }
        }

        static bool On => Manager.Host && ModConfig.Enabled.Value;
        static bool Working => On && SemiFunc.RunIsLevel();
        internal static int Level => RunManager.instance.levelsCompleted + 1;

        internal static PlayerAvatar Avatar(int actor)
        {
            if (!SemiFunc.IsMultiplayer()) return actor == 1 ? PlayerAvatar.instance : null;
            foreach (var a in SemiFunc.PlayerGetAll()) if (a && a.photonView && a.photonView.Owner?.ActorNumber == actor) return a;
            return null;
        }

        internal static int Actor(PlayerAvatar a) => !a ? 0 : !SemiFunc.IsMultiplayer() ? 1 : a.photonView && a.photonView.Owner != null ? a.photonView.Owner.ActorNumber : 0;

        /// <summary>Host: this happened. No player means the whole crew.</summary>
        internal static void Emit(string id, PlayerAvatar who, double value = 0, PlayerAvatar other = null)
        {
            if (!On || !RunManager.instance || SemiFunc.RunIsTutorial() || SemiFunc.MenuLevel()) return;
            string name = "", steam = "", victim = "";
            if (who)
                try { name = SemiFunc.PlayerGetName(who); steam = SemiFunc.PlayerGetSteamID(who); if (other) victim = SemiFunc.PlayerGetName(other); }
                catch (Exception e) { Plugin.Log.LogDebug(e.Message); }
            var level = RunManager.instance.levelCurrent;
            // In the shop, the level is the one that was just finished.
            int number = SemiFunc.RunIsShop() ? Mathf.Max(1, Level - 1) : Level;
            Manager.Instance.Record(id, name, steam, value, number, level ? level.NarrativeName : "", victim);
        }

        static void Safely(Action a)
        {
            try { a(); }
            catch (Exception e) { Plugin.Log.LogWarning(e); }
        }

        // ---- Every machine: cosmetics. Only the player's own game knows them. ----

        static RoundDirector told;
        static int owned = -1;
        static float countAt;

        /// <summary>Tells the host once per level, and again after each new cosmetic.</summary>
        static void CountCosmetics()
        {
            if (Time.unscaledTime < countAt) return;
            countAt = Time.unscaledTime + 2;
            var meta = MetaManager.instance;
            if (!meta || !RoundDirector.instance || !RunManager.instance || !PlayerAvatar.instance || !GameDirector.instance || !LevelGenerator.Instance || !LevelGenerator.Instance.Generated ||
                GameDirector.instance.currentState != GameDirector.gameState.Main || SemiFunc.MenuLevel() || SemiFunc.RunIsTutorial()) return;
            int count = 0;
            bool ultra = false;
            foreach (int i in meta.cosmeticUnlocks)
            {
                if (i < 0 || i >= meta.cosmeticAssets.Count || !meta.cosmeticAssets[i]) continue;
                count++;
                if (meta.cosmeticAssets[i].rarity == SemiFunc.Rarity.UltraRare) ultra = true;
            }
            if (told == RoundDirector.instance && count == owned) return;
            told = RoundDirector.instance;
            owned = count;
            Manager.Instance.ReportCosmetics(count, ultra);
        }

        /// <summary>Host: a player's collection. Every save keeps what is new to it.</summary>
        internal static void Collection(PlayerAvatar who, int count, bool ultra)
        {
            if (!who) return;
            if (Catalog.Valid(Catalog.Find("wardrobe"), count)) Emit("wardrobe", who, count);
            if (ultra) Emit("ultra_rare", who);
        }

        // ---- Host: the level ----

        static RoundDirector round;
        static float started;
        static int deaths;
        static readonly Dictionary<int, (Cause cause, int culprit, float height, float at)> causes = new Dictionary<int, (Cause, int, float, float)>();

        internal static void Tick()
        {
            TrackHeight();
            CountCosmetics();
            if (!On || !RunManager.instance || !RoundDirector.instance || !GameDirector.instance) return;
            Links.Tick();
            if (round == RoundDirector.instance || !LevelGenerator.Instance || !LevelGenerator.Instance.Generated || GameDirector.instance.currentState != GameDirector.gameState.Main) return;
            round = RoundDirector.instance;
            started = Time.time;
            deaths = 0;
            causes.Clear();
            Links.NewLevel();
            if (RunManager.instance.levelsCompleted == 0) Links.NewRun();
            if (Working && Level >= 2) Emit("deepest", null, Level);
        }

        internal static float LevelTime => round && round == RoundDirector.instance ? Time.time - started : -1;
        internal static int LevelDeaths => deaths;

        internal static void CauseFrom(int actor, Cause cause, int culprit, float height)
        {
            if (On) causes[actor] = (cause, culprit, height, Time.time);
        }

        [HarmonyPatch(typeof(RunManager), nameof(RunManager.ChangeLevel))]
        static class LevelEnds
        {
            static void Prefix(RunManager __instance, bool _completedLevel, bool _levelFailed)
            {
                if (!Working || __instance.restarting || round != RoundDirector.instance) return;
                Safely(() =>
                {
                    if (_completedLevel || _levelFailed)
                    {
                        int haul = RoundDirector.instance.totalHaul;
                        if (haul > 0) Emit("big_haul", null, haul);
                    }
                    if (_levelFailed)
                    {
                        if (__instance.levelsCompleted == 0) Emit("day_one", null);
                    }
                    else if (_completedLevel)
                    {
                        if (deaths == 0) Emit("clean_shift", null);
                        PlayerAvatar alive = null;
                        int crew = 0, standing = 0;
                        foreach (var p in SemiFunc.PlayerGetAll())
                        {
                            if (!p) continue;
                            crew++;
                            if (p.isDisabled || p.deadSet) continue;
                            standing++;
                            alive = p;
                        }
                        if (crew >= 2 && standing == 1) Emit("last_standing", alive);
                    }
                    round = null;       // the level counts once
                });
                Manager.Instance.SaveNow();
            }
        }

        // ---- Host: monsters ----

        static HurtCollider weapon;
        static PhysGrabObjectImpactDetector thrown;

        [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
        static class MonsterHitByWeapon
        {
            static void Prefix(HurtCollider __instance) => weapon = __instance;
            static void Finalizer() => weapon = null;
        }

        [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), "OnCollisionStay")]
        static class MonsterHitByObject
        {
            // Called for every contact in the level: two assignments, nothing else.
            static void Prefix(PhysGrabObjectImpactDetector __instance) => thrown = __instance;
            static void Postfix() => thrown = null;
        }

        [HarmonyPatch(typeof(EnemyHealth), "Death")]
        static class MonsterDeath
        {
            static void Prefix(EnemyHealth __instance)
            {
                if (!Working) return;
                Safely(() =>
                {
                    PlayerAvatar killer = null;
                    if (weapon)
                    {
                        if (weapon.playerCausingHurt) killer = weapon.playerCausingHurt;
                        else if (weapon.enemyHost) return;      // monsters do their own thing
                    }
                    else if (thrown && thrown.physGrabObject) killer = thrown.physGrabObject.lastPlayerGrabbing;
                    Emit("first_blood", killer);
                    Emit("hunter", killer);
                    if (Links.Lured(__instance.gameObject)) Emit("dinner_bell", killer);
                });
            }
        }

        // ---- The victim's machine: what killed me ----

        static HurtCollider hitBy;
        static bool crashing, ownFall;
        static float peak, still, lastY;

        static void TrackHeight()
        {
            var c = PlayerController.instance;
            if (!c || !c.CollisionController) return;
            float y = c.transform.position.y;
            still = Mathf.Abs(y - lastY) < .012f ? still + Time.deltaTime : 0;
            lastY = y;
            peak = c.CollisionController.Grounded || still > .35f ? y : Mathf.Max(peak, y);
        }

        [HarmonyPatch(typeof(HurtCollider), "PlayerHurt")]
        static class PlayerHit
        {
            static void Prefix(HurtCollider __instance) => hitBy = __instance;
            static void Finalizer() => hitBy = null;
        }

        [HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.ImpactHurtSet))]
        static class CrashSource
        {
            // The game's own fall damage is the only call with half a second and no attacker. The rest was somebody's fault.
            static void Prefix(PlayerTumble __instance, float _time)
            {
                if (__instance.playerAvatar && __instance.playerAvatar.isLocal) ownFall = !hitBy && Mathf.Approximately(_time, .5f);
            }
        }

        [HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.BreakImpact))]
        static class PlayerCrash
        {
            static void Prefix() => crashing = ownFall;
            static void Finalizer() => crashing = false;
        }

        [HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.HitEnemy))]
        static class PlayerRammed
        {
            static void Prefix() => crashing = true;
            static void Finalizer() => crashing = false;
        }

        [HarmonyPatch(typeof(PlayerAvatar), nameof(PlayerAvatar.PlayerDeath))]
        static class PlayerDies
        {
            static void Prefix(PlayerAvatar __instance, int enemyIndex)
            {
                if (!ModConfig.Enabled.Value || __instance.deadSet || !__instance.isLocal || !SemiFunc.RunIsLevel()) return;
                Safely(() =>
                {
                    var cause = Cause.Unknown;
                    int culprit = 0;
                    if (hitBy)
                    {
                        if (hitBy.playerCausingHurt && hitBy.playerCausingHurt != __instance) { cause = Cause.Teammate; culprit = Actor(hitBy.playerCausingHurt); }
                        else if (hitBy.deathPit) cause = Cause.Pit;
                        else if (enemyIndex >= 0) cause = Cause.Monster;
                    }
                    else if (crashing) cause = Cause.Fall;
                    else if (enemyIndex >= 0) cause = Cause.Monster;
                    Manager.Instance.ReportCause(cause, culprit, Mathf.Clamp(peak - __instance.transform.position.y, 0, 500));
                });
            }
        }

        [HarmonyPatch(typeof(PlayerAvatar), "PlayerDeathRPC")]
        static class PlayerDead
        {
            static void Prefix(PlayerAvatar __instance, out bool __state) => __state = __instance.deadSet;

            static void Postfix(PlayerAvatar __instance, bool __state)
            {
                if (__state || !__instance.deadSet || !Working || round != RoundDirector.instance) return;
                Safely(() =>
                {
                    deaths++;
                    Emit("most_deaths", __instance);
                    float time = LevelTime;
                    if (time >= 0 && time <= 120) Emit("fast_exit", __instance, Mathf.Max(.1f, time));
                    int actor = Actor(__instance);
                    if (!causes.TryGetValue(actor, out var c) || Time.time - c.at > 5) return;
                    causes.Remove(actor);
                    if (c.cause == Cause.Fall || c.cause == Cause.Pit) Emit("gravity", __instance, c.height);
                    else if (c.cause == Cause.Teammate && c.culprit != actor && Avatar(c.culprit) is PlayerAvatar shooter && shooter) Emit("friendly_fire", shooter, 0, __instance);
                });
            }
        }

        // ---- Host: valuables ----

        static void Extracted(GameObject o)
        {
            var v = o ? o.GetComponent<ValuableObject>() : null;
            if (!v) return;
            var body = o.GetComponent<PhysGrabObject>();
            var carrier = body ? body.lastPlayerGrabbing : null;
            // The bag of leftover money is always intact, that is no feat.
            if (!o.GetComponent<SurplusValuable>() && v.dollarValueOriginal > 0 && v.dollarValueCurrent >= v.dollarValueOriginal - .5f) Emit("mint", carrier, Mathf.Floor(v.dollarValueCurrent));
            if (Links.Cursed(o)) Emit("bad_idea", carrier);
        }

        [HarmonyPatch(typeof(ExtractionPoint), "DestroyAllPhysObjectsInHaulList")]
        static class ExtractAll
        {
            static void Prefix()
            {
                if (Working && RoundDirector.instance) Safely(() => { foreach (var o in RoundDirector.instance.dollarHaulList) Extracted(o); });
            }
        }

        [HarmonyPatch(typeof(ExtractionPoint), "DestroyTheFirstPhysObjectsInHaulList")]
        static class ExtractOne
        {
            // The method may take a cosmetic box instead: only count the valuable if the list got shorter. Its object lives until the end of the frame.
            static void Prefix(out (GameObject first, int count) __state)
            {
                var list = RoundDirector.instance ? RoundDirector.instance.dollarHaulList : null;
                __state = list != null && list.Count > 0 ? (list[0], list.Count) : (null, 0);
            }
            static void Postfix((GameObject first, int count) __state)
            {
                if (__state.first && Working && RoundDirector.instance.dollarHaulList.Count < __state.count) Safely(() => Extracted(__state.first));
            }
        }

        [HarmonyPatch(typeof(PhysGrabObjectImpactDetector), nameof(PhysGrabObjectImpactDetector.DestroyObject))]
        static class Broken
        {
            static void Prefix(PhysGrabObjectImpactDetector __instance, bool forced)
            {
                if (!Working || __instance.destroyDisable && !forced) return;
                var v = __instance.valuableObject;
                var body = __instance.physGrabObject;
                // Monster orbs vanish by themselves. Extraction uses another method.
                if (!v || !body || body.dead || __instance.GetComponent<EnemyValuable>()) return;
                Safely(() => Emit("expensive_oops", body.lastPlayerGrabbing, Mathf.Floor(Mathf.Max(v.dollarValueOriginal, v.dollarValueCurrent))));
            }
        }

        // ---- Host: the arena ----

        [HarmonyPatch(typeof(Arena), nameof(Arena.CrownGrabRPC))]
        static class Crown
        {
            static void Prefix(Arena __instance, out bool __state) => __state = __instance.winnerPlayer;
            static void Postfix(Arena __instance, bool __state)
            {
                if (__state || !On || !__instance.winnerPlayer) return;
                // The value is the size of the crew: alone, the plaque says so.
                Safely(() => Emit("crown", __instance.winnerPlayer, SemiFunc.PlayerGetAll().Count));
            }
        }
    }
}
