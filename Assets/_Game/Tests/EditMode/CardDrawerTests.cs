using System.Collections.Generic;
using System.Linq;
using KngChak.Data;
using KngChak.Upgrades;
using NUnit.Framework;

namespace KngChak.Tests
{
    public class CardDrawerTests
    {
        private const int Seed = 1234;
        private UpgradeTestUtil _u;
        private RunUpgrades _run;

        [SetUp]
        public void SetUp()
        {
            _u = new UpgradeTestUtil();
            _run = new RunUpgrades();
        }

        [TearDown]
        public void TearDown() => _u.Cleanup();

        [Test]
        public void No_card_appears_twice_in_one_offer()
        {
            var pool = _u.Pool(
                _u.Card("A", UpgradeFamily.Flame), _u.Card("B", UpgradeFamily.Flame),
                _u.Card("C", UpgradeFamily.Flame), _u.Card("D", UpgradeFamily.Flame));

            for (int seed = 0; seed < 50; seed++)
            {
                var offer = CardDrawer.Draw(pool, _run, 3, new System.Random(seed));
                Assert.AreEqual(3, offer.Count);
                Assert.AreEqual(3, offer.Distinct().Count(), $"seed {seed}");
            }
        }

        [Test]
        public void A_maxed_card_is_never_offered()
        {
            var maxed = _u.Card("Maxed", UpgradeFamily.Orbit, 1);
            var pool = _u.Pool(maxed, _u.Card("A", UpgradeFamily.Flame), _u.Card("B", UpgradeFamily.Spear),
                _u.Card("C", UpgradeFamily.Orbit));
            _run.Take(maxed);

            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.DoesNotContain(CardDrawer.Draw(pool, _run, 3, new System.Random(seed)), maxed);
        }

        [Test]
        public void With_cards_left_in_3_families_all_3_families_are_offered()
        {
            var pool = _u.Pool(
                _u.Card("F1", UpgradeFamily.Flame), _u.Card("F2", UpgradeFamily.Flame), _u.Card("F3", UpgradeFamily.Flame),
                _u.Card("S1", UpgradeFamily.Spear), _u.Card("S2", UpgradeFamily.Spear),
                _u.Card("O1", UpgradeFamily.Orbit));

            for (int seed = 0; seed < 50; seed++)
            {
                var families = CardDrawer.Draw(pool, _run, 3, new System.Random(seed)).Select(c => c.Family);
                CollectionAssert.AreEquivalent(
                    new[] { UpgradeFamily.Flame, UpgradeFamily.Spear, UpgradeFamily.Orbit }, families, $"seed {seed}");
            }
        }

        [Test]
        public void A_General_card_does_not_stop_a_second_family_being_offered()
        {
            var general = _u.Card("Shield Plating", UpgradeFamily.General, 1);
            var pool = _u.Pool(general,
                _u.Card("F1", UpgradeFamily.Flame), _u.Card("F2", UpgradeFamily.Flame),
                _u.Card("S1", UpgradeFamily.Spear));

            bool sawGeneral = false;
            for (int seed = 0; seed < 100; seed++)
            {
                var offer = CardDrawer.Draw(pool, _run, 3, new System.Random(seed));
                if (!offer.Contains(general)) continue;
                sawGeneral = true;
                // General, then one Flame and one Spear: never two Flames while Spear is still left
                Assert.AreEqual(1, offer.Count(c => c.Family == UpgradeFamily.Flame), $"seed {seed}");
                Assert.AreEqual(1, offer.Count(c => c.Family == UpgradeFamily.Spear), $"seed {seed}");
            }
            Assert.IsTrue(sawGeneral, "General was never offered in 100 seeds");
        }

        [Test]
        public void Only_2_cards_left_offers_2_and_none_left_offers_none()
        {
            var a = _u.Card("A", UpgradeFamily.Flame, 1);
            var b = _u.Card("B", UpgradeFamily.Spear, 1);
            var c = _u.Card("C", UpgradeFamily.Orbit, 1);
            var pool = _u.Pool(a, b, c);

            _run.Take(a);
            Assert.AreEqual(2, CardDrawer.Draw(pool, _run, 3, new System.Random(Seed)).Count);

            _run.Take(b);
            _run.Take(c);
            Assert.AreEqual(0, CardDrawer.Draw(pool, _run, 3, new System.Random(Seed)).Count);
        }

        [Test]
        public void The_same_seed_gives_the_same_offers()
        {
            var cards = new List<UpgradeDefinition>();
            foreach (UpgradeFamily f in new[] { UpgradeFamily.Flame, UpgradeFamily.Spear, UpgradeFamily.Orbit })
                for (int i = 0; i < 3; i++) cards.Add(_u.Card($"{f}{i}", f));
            cards.Add(_u.Card("General", UpgradeFamily.General, 1));
            var pool = _u.Pool(cards.ToArray());

            var r1 = new System.Random(Seed);
            var r2 = new System.Random(Seed);
            for (int pick = 0; pick < 5; pick++)
                CollectionAssert.AreEqual(CardDrawer.Draw(pool, _run, 3, r1), CardDrawer.Draw(pool, _run, 3, r2));
        }

        [Test]
        public void Every_candidate_can_come_up()
        {
            var cards = Enumerable.Range(0, 6).Select(i => _u.Card($"F{i}", UpgradeFamily.Flame)).ToArray();
            var pool = _u.Pool(cards);
            var seen = new HashSet<UpgradeDefinition>();
            var random = new System.Random(Seed);

            for (int i = 0; i < 200; i++)
                seen.UnionWith(CardDrawer.Draw(pool, _run, 1, random));

            Assert.AreEqual(cards.Length, seen.Count);
        }
    }
}
