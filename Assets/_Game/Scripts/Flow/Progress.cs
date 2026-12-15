using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>
    /// What the player has unlocked, saved between sessions: planets in order, then endless once the last one is cleared.
    /// The planet list is names only until DistrictDefinition exists (#53); every planet plays as Ember until then.
    /// </summary>
    public static class Progress
    {
        public static readonly string[] Planets = { "EMBER", "GLACIER", "FOUNDRY" };

        /// <summary>Prefix for the saved keys. Tests change it so they never touch the player's save.</summary>
        public static string KeyPrefix = "kc.";

        private static string UnlockedKey => KeyPrefix + "planetsUnlocked";
        private static string EndlessKey => KeyPrefix + "endless";
        private static string SelectedKey => KeyPrefix + "planet";
        private static string EndlessSelectedKey => KeyPrefix + "endlessSelected";

        /// <summary>How many planets are open, from the first. Always at least 1.</summary>
        public static int PlanetsUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, Planets.Length);

        public static bool IsUnlocked(int planet) => planet >= 0 && planet < PlanetsUnlocked;

        public static bool EndlessUnlocked => PlayerPrefs.GetInt(EndlessKey, 0) == 1;

        /// <summary>The planet the next run is on.</summary>
        public static int Selected => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, PlanetsUnlocked - 1);

        /// <summary>True when endless is picked instead of a planet. Endless itself isn't built yet.</summary>
        public static bool EndlessSelected => EndlessUnlocked && PlayerPrefs.GetInt(EndlessSelectedKey, 0) == 1;

        /// <summary>Picks a planet for the next run. Locked planets are refused.</summary>
        public static bool Select(int planet)
        {
            if (!IsUnlocked(planet)) return false;
            PlayerPrefs.SetInt(SelectedKey, planet);
            PlayerPrefs.SetInt(EndlessSelectedKey, 0);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Picks endless for the next run, once it's unlocked.</summary>
        public static bool SelectEndless()
        {
            if (!EndlessUnlocked) return false;
            PlayerPrefs.SetInt(EndlessSelectedKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// Call when a run on the selected planet is cleared. Unlocks the next planet, or endless after the last one.
        /// </summary>
        /// <returns>What was just unlocked ("GLACIER", "ENDLESS"), or null if nothing new.</returns>
        public static string RecordClear()
        {
            if (EndlessSelected) return null;
            int next = Selected + 1;
            if (next < Planets.Length)
            {
                if (IsUnlocked(next)) return null;
                PlayerPrefs.SetInt(UnlockedKey, next + 1);
                PlayerPrefs.Save();
                return Planets[next];
            }
            if (EndlessUnlocked) return null;
            PlayerPrefs.SetInt(EndlessKey, 1);
            PlayerPrefs.Save();
            return "ENDLESS";
        }

        /// <summary>Forgets everything. For tests and a future "reset progress" setting.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(EndlessKey);
            PlayerPrefs.DeleteKey(SelectedKey);
            PlayerPrefs.DeleteKey(EndlessSelectedKey);
        }
    }
}
