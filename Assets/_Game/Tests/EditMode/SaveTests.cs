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
            Cosmetics.KeyPrefix = "kc.test.";
            Cosmetics.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Cosmetics.Clear();
            Cosmetics.KeyPrefix = _savedPrefix;
        }

        [Test]
        public void Skins_are_on_the_device_not_in_memory()
        {
            Cosmetics.Earn(Milestone.FirstPerfect);

            // what a fresh launch would read back
            Assert.AreEqual("flame_magenta", PlayerPrefs.GetString("kc.test.skins"));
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
            CollectionAssert.AreEqual(new[] { "MAGENTA FLAME" }, Cosmetics.RecordRun(perfects: 1));
            Assert.IsTrue(Cosmetics.IsUnlocked("flame_magenta"));
            Assert.IsEmpty(Cosmetics.RecordRun(perfects: 2));
        }

        [Test]
        public void A_run_without_a_perfect_earns_nothing()
        {
            Assert.IsEmpty(Cosmetics.RecordRun(perfects: 0));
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
        public void Results_line_lists_new_skins()
        {
            Assert.AreEqual("", ResultsScreen.UnlockText(new List<string>()));
            Assert.AreEqual("NEW SKIN: MAGENTA FLAME", ResultsScreen.UnlockText(new List<string> { "MAGENTA FLAME" }));
            Assert.AreEqual("NEW SKINS: ONE, TWO",
                ResultsScreen.UnlockText(new List<string> { "ONE", "TWO" }));
        }
    }
}
