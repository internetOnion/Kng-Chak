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
        FlawlessClear = 1,   // clear a planet without the planet being hit
        ClearGlacier = 2,
        ClearFoundry = 3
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
    /// Every part starts on "default". The skin art and showing it on the ship come with the ship art (#80).
    /// </summary>
    public static class Cosmetics
    {
        public const string Default = "default";

        /// <summary>For RecordRun: the run was endless, not on a planet.</summary>
        public const int NoPlanet = -1;

        public static readonly Skin[] Catalogue =
        {
            new Skin("flame_magenta", ShipPart.Flame, "MAGENTA FLAME", Milestone.FirstPerfect),
            new Skin("nose_gold", ShipPart.Nose, "GOLD NOSE", Milestone.FlawlessClear),
            new Skin("body_frost", ShipPart.Body, "FROST BODY", Milestone.ClearGlacier),
            new Skin("engine_forge", ShipPart.Engine, "FORGE ENGINE", Milestone.ClearFoundry),
        };

        /// <summary>Prefix for the saved keys. Tests change it so they never touch the player's save.</summary>
        public static string KeyPrefix = "kc.";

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
        /// <param name="planet">The planet the run was on (Progress.Planets index), or NoPlanet for endless.</param>
        /// <returns>The names of the skins this run earned. Empty if none.</returns>
        public static List<string> RecordRun(bool cleared, int planet, int perfects, int planetHits)
        {
            var earned = new List<string>();
            void Add(Milestone m)
            {
                var name = Earn(m);
                if (name != null) earned.Add(name);
            }
            if (perfects > 0) Add(Milestone.FirstPerfect);
            if (cleared && planet != NoPlanet && planetHits == 0) Add(Milestone.FlawlessClear);
            if (cleared && planet == 1) Add(Milestone.ClearGlacier);
            if (cleared && planet == 2) Add(Milestone.ClearFoundry);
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
            return true;
        }

        /// <summary>Forgets every skin. For tests and a future "reset progress" setting.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            foreach (ShipPart part in System.Enum.GetValues(typeof(ShipPart))) PlayerPrefs.DeleteKey(EquippedKey(part));
        }

        private static List<string> UnlockedIds()
        {
            string saved = PlayerPrefs.GetString(UnlockedKey, "");
            return saved.Length == 0 ? new List<string>() : new List<string>(saved.Split(','));
        }
    }
}
