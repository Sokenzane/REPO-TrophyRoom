using System;
using System.Collections.Generic;
using System.Globalization;

namespace TrophyRoom
{
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["1. General"] = "1. Général", ["2. Room"] = "2. Salle", ["3. Developer"] = "3. Développement", ["Language"] = "Langue"
        };
        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>();
        internal static void Register(string section, string key, string label, string description)
        {
            ConfigNamesFr[key] = label;
            ConfigDescFr[section + "|" + key] = description;
        }

        internal static string Title => T("Trophy Room", "Salle des trophées");

        sealed class Words
        {
            public readonly string Name, NameFr, Done, DoneFr, Hint, HintFr;
            public Words(string name, string nameFr, string done, string doneFr, string hint, string hintFr)
            { Name = name; NameFr = nameFr; Done = done; DoneFr = doneFr; Hint = hint; HintFr = hintFr; }
        }

        static readonly Dictionary<string, Words> words = new Dictionary<string, Words>
        {
            ["first_blood"] = new Words("First Blood", "Premier sang",
                "The first monster killed. The others took it personally.", "Le premier monstre tué. Les autres l'ont mal pris.",
                "Kill a monster.", "Tuer un monstre."),
            ["hunter"] = new Words("Hunter", "Chasseur",
                "25 monsters killed. HR counts this as overtime.", "25 monstres tués. Les RH comptent ça en heures sup.",
                "Kill 25 monsters, all runs together.", "Tuer 25 monstres, toutes parties confondues."),
            ["mint"] = new Words("Mint Condition", "État neuf",
                "Extracted without a scratch. Nobody believed it.", "Extrait sans une rayure. Personne n'y a cru.",
                "Extract a valuable that hasn't lost a single dollar.", "Extraire un objet qui n'a pas perdu un seul dollar."),
            ["big_haul"] = new Words("Big Haul", "Gros butin",
                "Most money extracted in one level. The Taxman says thanks.", "Plus gros total extrait en un niveau. Le Taxman dit merci.",
                "Finish a level with money extracted.", "Terminer un niveau avec de l'argent extrait."),
            ["clean_shift"] = new Words("Clean Shift", "Service impeccable",
                "A whole level and nobody died. Suspicious.", "Un niveau entier sans un mort. Suspect.",
                "Complete a level without a single death.", "Terminer un niveau sans aucun mort."),
            ["deepest"] = new Words("Deepest Yet", "Au plus profond",
                "The deepest level reached. It doesn't get better further down.", "Le niveau le plus profond atteint. Plus bas, ce n'est pas mieux.",
                "Reach level 2 or deeper.", "Atteindre le niveau 2 ou plus."),
            ["last_standing"] = new Words("Last One Standing", "Dernier debout",
                "Finished the level alone. The others were very supportive heads.", "A fini le niveau tout seul. Les autres encourageaient, en têtes.",
                "Complete a level with one survivor, in a crew of two or more.", "Terminer un niveau avec un seul survivant, à deux joueurs ou plus."),
            ["crown"] = new Words("The Crown", "La couronne",
                "King of the losers. Still a king.", "Roi des perdants. Roi quand même.",
                "Lose a run, then take the crown in the arena.", "Perdre une partie, puis prendre la couronne dans l'arène."),

            ["wardrobe"] = new Words("Full Wardrobe", "Penderie pleine",
                "Most cosmetics unlocked. Taste sold separately.", "Le plus de cosmétiques débloqués. Le bon goût est vendu à part.",
                "Own 25 cosmetics.", "Posséder 25 cosmétiques."),
            ["ultra_rare"] = new Words("One in a Million", "Une chance sur un million",
                "Owns an ultra rare cosmetic. Monsters are not impressed.", "Possède un cosmétique ultra rare. Les monstres s'en fichent.",
                "Unlock an ultra rare cosmetic, the orange kind.", "Débloquer un cosmétique ultra rare, ceux en orange."),

            ["expensive_oops"] = new Words("Expensive Oops", "Oups, c'était cher",
                "The most expensive thing ever broken here.", "L'objet le plus cher jamais cassé ici.",
                "Break a valuable. Preferably not.", "Casser un objet de valeur. De préférence, non."),
            ["most_deaths"] = new Words("Frequent Dier", "Abonné à la mort",
                "Most deaths, all runs together. The tenth one is free.", "Le plus de morts, toutes parties confondues. La dixième est offerte.",
                "Die 5 times.", "Mourir 5 fois."),
            ["gravity"] = new Words("Gravity", "Gravité",
                "Longest fatal fall. The floor won.", "Plus longue chute mortelle. Le sol a gagné.",
                "Die in a pit, or by crashing into something on your own.", "Mourir dans un trou, ou en s'écrasant sans l'aide de personne."),
            ["friendly_fire"] = new Words("Friendly Fire", "Tir ami",
                "Killed a teammate. Says it was an accident.", "A tué un coéquipier. Dit que c'était un accident.",
                "Get killed by a teammate.", "Se faire tuer par un coéquipier."),
            ["fast_exit"] = new Words("Express Exit", "Sortie express",
                "Fastest death after clocking in.", "Mort la plus rapide après la prise de poste.",
                "Die within two minutes of a level's start.", "Mourir dans les deux premières minutes d'un niveau."),
            ["day_one"] = new Words("Fired on Day One", "Viré le premier jour",
                "The whole crew, wiped out on level 1.", "Toute l'équipe, éliminée au niveau 1.",
                "Lose the run on level 1.", "Perdre la partie au niveau 1."),
            ["bad_beat"] = new Words("Bad Beat", "Mauvaise pioche",
                "Biggest loss on one blackjack hand. It was the crew's money.", "Plus grosse perte sur une main de blackjack. C'était l'argent de l'équipe.",
                "Lose a hand of blackjack in the shop's basement.", "Perdre une main de blackjack au sous-sol du magasin."),
            ["starved"] = new Words("Starved to Death", "L'a laissé mourir de faim",
                "Two levels switched off, and still no kibble. The dog is gone.", "Deux niveaux éteint, et toujours pas de croquettes. Le chien est parti.",
                "Lose your robot dog to hunger, for good.", "Perdre ton chien robot de faim, pour de bon."),

            ["house_loses"] = new Words("The House Loses", "La banque saute",
                "Beat the dealer five times in a row. He checked his sleeves.", "A battu le croupier cinq fois de suite. Il a vérifié ses manches.",
                "Beat the blackjack dealer five times in a row.", "Battre le croupier du blackjack cinq fois de suite."),
            ["soft_touch"] = new Words("Soft Touch", "Doigts de fée",
                "Opened a safe without one wrong number.", "A ouvert un coffre sans un seul mauvais numéro.",
                "Crack a safe without a mistake.", "Ouvrir un coffre-fort sans une erreur."),
            ["jackpot"] = new Words("Back from the Dead", "Retour gagnant",
                "Died, spun the wheel, came back to work.", "Mort, a tourné la roue, est revenu bosser.",
                "Win the resurrection on the Death Lottery wheel.", "Gagner la résurrection à la roue de la mort."),
            ["party_pooper"] = new Words("Party Pooper", "Fin de la fête",
                "The bouncy castle is gone for good. No refund.", "Le château gonflable a éclaté pour de bon. Non remboursé.",
                "Let a bouncy castle burst.", "Laisser éclater un château gonflable."),
            ["exact_change"] = new Words("Exact Change", "L'appoint",
                "10 purchases from vending machines. Dinner is served.", "10 achats aux distributeurs. Le dîner est servi.",
                "Buy 10 things from vending machines, all runs together.", "Faire 10 achats aux distributeurs, toutes parties confondues."),
            ["dinner_bell"] = new Words("Dinner Bell", "À table",
                "Killed a monster that came for the toy.", "A tué un monstre venu pour le jouet.",
                "Kill a monster lured by a bait.", "Tuer un monstre attiré par un appât."),
            ["bad_idea"] = new Words("Bad Idea", "Mauvaise idée",
                "Extracted a cursed object. It's the Taxman's problem now.", "A extrait un objet maudit. C'est le problème du Taxman, maintenant.",
                "Extract a cursed valuable.", "Extraire un objet maudit."),
            ["overachiever"] = new Words("Overachiever", "Du zèle",
                "Three contracts in one level. The others look bad now.", "Trois contrats en un niveau. Les autres passent pour des fainéants.",
                "Complete three Taxman contracts in one level.", "Remplir trois contrats du Taxman en un niveau."),
            ["regular_customer"] = new Words("Regular Customer", "Client fidèle",
                "Bought something with no receipt.", "A acheté quelque chose sans reçu.",
                "Buy an item from the black market vendor.", "Acheter un objet au vendeur du marché noir."),
            ["good_boy"] = new Words("Good Boy", "Bon chien",
                "The dog brought back 25 objects. That's more than some of the crew.", "Le chien a rapporté 25 objets. Plus que certains membres de l'équipe.",
                "Have your robot dog fetch 25 objects, all runs together.", "Faire rapporter 25 objets par ton chien robot, toutes parties confondues."),
            ["ate_the_quota"] = new Words("Dog Ate the Quota", "Le chien a mangé le quota",
                "Nobody fed the dog, so it started on the merchandise.", "Personne n'a nourri le chien, alors il a entamé la marchandise.",
                "Leave your robot dog starving until it bites an object.", "Laisser ton chien robot affamé jusqu'à ce qu'il morde un objet."),
        };

        internal static string Name(string id) => words.TryGetValue(id, out var w) ? T(w.Name, w.NameFr) : id;
        internal static string Hint(string id) => words.TryGetValue(id, out var w) ? T(w.Hint, w.HintFr) : "";
        internal static string Done(Entry e)
        {
            if (e.Id == "crown" && e.Value == 1) return T("Took the crown alone. The competition was weak.", "A pris la couronne en solo. La concurrence était faible.");
            return words.TryGetValue(e.Id, out var w) ? T(w.Done, w.DoneFr) : "";
        }

        internal static string Who(Entry e) => e.Player == "" ? T("The crew", "L'équipe") : e.Other == "" ? e.Player : e.Player + T(" on ", " sur ") + e.Other;

        internal static string Mod(string guid)
        {
            switch (guid)
            {
                case Catalog.Casino: return "Casino Heist";
                case Catalog.Safes: return "Safe Cracking";
                case Catalog.Lottery: return "Death Lottery";
                case Catalog.Pet: return "Company Pet";
                case Catalog.Castle: return "Bouncy Castle";
                case Catalog.Vending: return "Vending Machines";
                case Catalog.Bait: return "Monster Bait";
                case Catalog.Cursed: return "Cursed Valuables";
                case Catalog.Taxman: return "Taxman Contracts";
                case Catalog.Market: return "Black Market";
                default: return guid;
            }
        }

        static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US"), Inv = CultureInfo.InvariantCulture;

        /// <summary>The record or the count, or an empty text when the trophy has none.</summary>
        internal static string Value(Entry e)
        {
            var t = Catalog.Find(e.Id);
            if (t == null) return "";
            switch (t.Unit)
            {
                case Unit.Dollars: return Money(e.Value);
                case Unit.Metres: return Decimal(e.Value) + " m";
                case Unit.Seconds: return Decimal(e.Value) + " s";
                case Unit.Level: return T("Level ", "Niveau ") + ((long)e.Value).ToString(Inv);
                case Unit.Cosmetics: return ((long)e.Value).ToString(Inv) + T(" cosmetics", " cosmétiques");
                case Unit.Times:
                    long n = t.Kind == Kind.Most ? (long)e.Value : e.Count;
                    return (t.Kind == Kind.Most ? T("Deaths: ", "Morts : ") : "x") + n.ToString(Inv);
                default: return t.Repeats && e.Count > 1 ? "x" + e.Count.ToString(Inv) : "";
            }
        }

        internal static string Money(double dollars)
        {
            string n = Math.Round(dollars).ToString("#,0", Us);
            return French ? n.Replace(',', '\u00a0') + "\u00a0$" : "$" + n;
        }

        static string Decimal(double v) { string n = v.ToString("0.0", Inv); return French ? n.Replace('.', ',') : n; }

        internal static string Date(long ticks) => ticks <= 0 ? "" :
            new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().ToString(French ? "dd/MM/yyyy" : "yyyy-MM-dd", Inv);

        internal static string Warning(Notice n)
        {
            switch (n)
            {
                case Notice.Restored: return T("The trophy file was damaged. A backup was restored.", "Le fichier des trophées était abîmé. Une sauvegarde a été reprise.");
                case Notice.Lost: return T("The trophy file is damaged and has no backup. It was kept aside.", "Le fichier des trophées est abîmé et n'a pas de sauvegarde. Il a été mis de côté.");
                case Notice.Newer: return T("These trophies come from a newer version of the mod. Nothing new is saved.", "Ces trophées viennent d'une version plus récente du mod. Rien de nouveau n'est enregistré.");
                case Notice.Unreadable: return T("The trophy file can't be read right now.", "Le fichier des trophées est illisible pour l'instant.");
                default: return "";
            }
        }
    }
}
