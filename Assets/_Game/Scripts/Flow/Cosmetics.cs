using System;
using System.Collections.Generic;
using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>A part of the ship that can wear a skin.</summary>
    public enum ShipPart
    {
        Nose = 0,
        Body = 1,
        Engine = 2,
        Flame = 3
    }

    /// <summary>Something the player can do once to earn a skin.</summary>
    public enum Milestone
    {
        FirstPerfect = 0,    // break a rock with a PERFECT
        FlawlessClear = 1    // clear a run without the planet being hit
    }

    /// <summary>One ship skin and the milestone that earns it.</summary>
    public readonly struct Skin
    {
        public readonly string Id;
        public readonly ShipPart Part;
        public readonly string Name;
        public readonly Milestone EarnedBy;

        public Skin(string id, ShipPart part, string name, Milestone earnedBy)
        {
            Id = id;
            Part = part;
            Name = name;
            EarnedBy = earnedBy;
        }
    }

    /// <summary>
    /// Ship skins earned through milestones, saved between sessions. Cosmetic only: never power.
    /// Every part starts on "default". SkinsPanel puts skins on; ShipArt (nose) and FlameView (flame) show them.
    /// </summary>
    public static class Cosmetics
    {
        public const string Default = "default";
        public const string MagentaFlame = "flame_magenta";
        public const string GoldNose = "nose_gold";

        public static readonly Skin[] Catalogue =
        {
            new Skin(MagentaFlame, ShipPart.Flame, "MAGENTA FLAME", Milestone.FirstPerfect),
            new Skin(GoldNose, ShipPart.Nose, "GOLD NOSE", Milestone.FlawlessClear),
        };

        /// <summary>Prefix for the saved keys. Tests change it so they never touch the player's save.</summary>
        public static string KeyPrefix = "kc.";

        /// <summary>
        /// Raised when a part changes skin.
        /// Consumers: ShipArt, FlameView, SkinsPanel
        /// </summary>
        public static event Action Changed;

        private static string UnlockedKey => KeyPrefix + "skins";
        private static string EquippedKey(ShipPart part) => KeyPrefix + "skin." + part;

        public static bool IsUnlocked(string id) => id == Default || UnlockedIds().Contains(id);

        /// <summary>Earns a milestone's skin.</summary>
        /// <returns>The skin's name if it's new, else null.</returns>
        public static string Earn(Milestone milestone)
        {
            foreach (var skin in Catalogue)
            {
                if (skin.EarnedBy != milestone) continue;
                var ids = UnlockedIds();
                if (ids.Contains(skin.Id)) return null;
                ids.Add(skin.Id);
                PlayerPrefs.SetString(UnlockedKey, string.Join(",", ids));
                PlayerPrefs.Save();
                return skin.Name;
            }
            return null;
        }

        /// <summary>
        /// Checks a finished run for milestones. Call once per run, from the results screen.
        /// </summary>
        /// <returns>The names of the skins this run earned. Empty if none.</returns>
        public static List<string> RecordRun(bool cleared, int perfects, int planetHits)
        {
            var earned = new List<string>();
            void Add(Milestone m)
            {
                var name = Earn(m);
                if (name != null) earned.Add(name);
            }
            if (perfects > 0) Add(Milestone.FirstPerfect);
            if (cleared && planetHits == 0) Add(Milestone.FlawlessClear);
            return earned;
        }

        /// <summary>The skin a part wears: "default" or an unlocked skin's id.</summary>
        public static string Equipped(ShipPart part)
        {
            string id = PlayerPrefs.GetString(EquippedKey(part), Default);
            return IsUnlocked(id) ? id : Default;
        }

        /// <summary>Puts a skin on its part. Locked skins, or a skin for another part, are refused.</summary>
        public static bool Equip(ShipPart part, string id)
        {
            if (id != Default)
            {
                if (!IsUnlocked(id)) return false;
                bool fits = false;
                foreach (var skin in Catalogue) if (skin.Id == id && skin.Part == part) fits = true;
                if (!fits) return false;
            }
            PlayerPrefs.SetString(EquippedKey(part), id);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts an earned skin on, or back to the default when it's already worn.</summary>
        public static void Toggle(Skin skin) => Equip(skin.Part, IsWorn(skin) ? Default : skin.Id);

        public static bool IsWorn(Skin skin) => Equipped(skin.Part) == skin.Id;

        /// <summary>What the player has to do to earn a milestone's skin.</summary>
        public static string HowToEarn(Milestone milestone) => milestone switch
        {
            Milestone.FirstPerfect => "Break a rock with a PERFECT",
            Milestone.FlawlessClear => "Save the planet without it getting hit",
            _ => ""
        };

        /// <summary>Forgets every skin. For tests and a future "reset progress" setting.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            foreach (ShipPart part in Enum.GetValues(typeof(ShipPart))) PlayerPrefs.DeleteKey(EquippedKey(part));
        }

        private static List<string> UnlockedIds()
        {
            string saved = PlayerPrefs.GetString(UnlockedKey, "");
            return saved.Length == 0 ? new List<string>() : new List<string>(saved.Split(','));
        }
    }
}
