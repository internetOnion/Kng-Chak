using System.Collections.Generic;
using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class SaveTests
    {
        private string _savedPrefix;

        [SetUp]
        public void SetUp()
        {
            // never touch the player's real save
            _savedPrefix = Cosmetics.KeyPrefix;
            Cosmetics.KeyPrefix = Progress.KeyPrefix = "kc.test.";
            Cosmetics.Clear();
            Progress.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Cosmetics.Clear();
            Progress.Clear();
            Cosmetics.KeyPrefix = Progress.KeyPrefix = _savedPrefix;
        }

        [Test]
        public void Unlocks_are_on_the_device_not_in_memory()
        {
            Progress.RecordClear();

            // what a fresh launch would read back
            Assert.AreEqual(2, PlayerPrefs.GetInt("kc.test.planetsUnlocked"));
            Assert.AreEqual(1, PlayerPrefs.GetInt("kc.test.endless"));
        }

        [Test]
        public void Every_part_starts_on_the_default_skin()
        {
            foreach (ShipPart part in System.Enum.GetValues(typeof(ShipPart)))
                Assert.AreEqual(Cosmetics.Default, Cosmetics.Equipped(part));
        }

        [Test]
        public void A_first_perfect_earns_the_magenta_flame_once()
        {
            CollectionAssert.AreEqual(new[] { "MAGENTA FLAME" }, Cosmetics.RecordRun(false, 0, perfects: 1, planetHits: 3));
            Assert.IsTrue(Cosmetics.IsUnlocked("flame_magenta"));
            Assert.IsEmpty(Cosmetics.RecordRun(false, 0, perfects: 2, planetHits: 0));
        }

        [Test]
        public void A_flawless_clear_earns_the_gold_nose()
        {
            CollectionAssert.AreEqual(new[] { "GOLD NOSE" }, Cosmetics.RecordRun(true, 0, perfects: 0, planetHits: 0));
        }

        [Test]
        public void A_clear_with_hits_or_a_failed_run_earns_no_flawless_skin()
        {
            Assert.IsEmpty(Cosmetics.RecordRun(true, 0, 0, planetHits: 1));
            Assert.IsEmpty(Cosmetics.RecordRun(false, 0, 0, planetHits: 0));
        }

        [Test]
        public void Clearing_Glacier_and_Foundry_earn_their_skins()
        {
            CollectionAssert.Contains(Cosmetics.RecordRun(true, 1, 0, 2), "FROST BODY");
            CollectionAssert.Contains(Cosmetics.RecordRun(true, 2, 0, 2), "FORGE ENGINE");
        }

        [Test]
        public void Only_unlocked_skins_for_that_part_can_be_worn()
        {
            Assert.IsFalse(Cosmetics.Equip(ShipPart.Flame, "flame_magenta"));   // locked

            Cosmetics.Earn(Milestone.FirstPerfect);
            Assert.IsFalse(Cosmetics.Equip(ShipPart.Nose, "flame_magenta"));    // wrong part
            Assert.IsTrue(Cosmetics.Equip(ShipPart.Flame, "flame_magenta"));
            Assert.AreEqual("flame_magenta", Cosmetics.Equipped(ShipPart.Flame));

            Assert.IsTrue(Cosmetics.Equip(ShipPart.Flame, Cosmetics.Default));
            Assert.AreEqual(Cosmetics.Default, Cosmetics.Equipped(ShipPart.Flame));
        }

        [Test]
        public void Every_milestone_has_exactly_one_skin()
        {
            foreach (Milestone m in System.Enum.GetValues(typeof(Milestone)))
            {
                int count = 0;
                foreach (var skin in Cosmetics.Catalogue) if (skin.EarnedBy == m) count++;
                Assert.AreEqual(1, count, m.ToString());
            }
        }

        [Test]
        public void Results_line_lists_planets_then_skins()
        {
            Assert.AreEqual("", ResultsScreen.UnlockText(new List<string>(), new List<string>()));
            Assert.AreEqual("GLACIER + ENDLESS UNLOCKED   ·   NEW SKIN: GOLD NOSE",
                ResultsScreen.UnlockText(new List<string> { "GLACIER", "ENDLESS" }, new List<string> { "GOLD NOSE" }));
            Assert.AreEqual("NEW SKINS: GOLD NOSE, MAGENTA FLAME",
                ResultsScreen.UnlockText(new List<string>(), new List<string> { "GOLD NOSE", "MAGENTA FLAME" }));
        }
    }
}
