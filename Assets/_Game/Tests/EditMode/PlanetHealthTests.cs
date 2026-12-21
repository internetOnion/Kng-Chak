using System.Collections.Generic;
using KngChak.Combat;
using KngChak.Flow;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class PlanetHealthTests
    {
        private GameObject _go;
        private PlanetHealth _planet;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Planet");
            _planet = _go.AddComponent<PlanetHealth>(); // starts at full HP (100)
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Starts_at_full_health()
        {
            Assert.AreEqual(100, _planet.HP);
            Assert.IsFalse(_planet.IsDead);
        }

        [Test]
        public void Damage_lowers_HP()
        {
            _planet.TakeDamage(30);

            Assert.AreEqual(70, _planet.HP);
        }

        [Test]
        public void Damage_never_goes_below_zero()
        {
            _planet.TakeDamage(150);

            Assert.AreEqual(0, _planet.HP);
            Assert.IsTrue(_planet.IsDead);
        }

        [Test]
        public void Died_and_GameOver_fire_once()
        {
            int died = 0;
            int gameOver = 0;
            _planet.Died += () => died++;
            System.Action onGameOver = () => gameOver++;
            GameEvents.OnGameOver += onGameOver;
            try
            {
                _planet.TakeDamage(60);
                _planet.TakeDamage(60); // the killing hit
                _planet.TakeDamage(60); // already dead: ignored
            }
            finally
            {
                GameEvents.OnGameOver -= onGameOver;
            }

            Assert.AreEqual(1, died);
            Assert.AreEqual(1, gameOver);
        }

        [Test]
        public void Heal_raises_HP()
        {
            _planet.TakeDamage(50);

            _planet.Heal(20);

            Assert.AreEqual(70, _planet.HP);
        }

        [Test]
        public void Heal_never_goes_above_max()
        {
            _planet.TakeDamage(10);

            _planet.Heal(50);

            Assert.AreEqual(100, _planet.HP);
        }

        [Test]
        public void Heal_does_nothing_when_dead()
        {
            _planet.TakeDamage(100);

            _planet.Heal(30);

            Assert.AreEqual(0, _planet.HP);
            Assert.IsTrue(_planet.IsDead);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Zero_or_negative_amounts_are_ignored(int amount)
        {
            _planet.TakeDamage(40);
            var changes = new List<int>();
            _planet.HPChanged += changes.Add;

            _planet.TakeDamage(amount);
            _planet.Heal(amount);

            Assert.AreEqual(60, _planet.HP);
            Assert.IsEmpty(changes);
        }

        [Test]
        public void HPChanged_reports_each_new_value()
        {
            var changes = new List<int>();
            _planet.HPChanged += changes.Add;

            _planet.TakeDamage(30);
            _planet.Heal(10);
            _planet.Heal(50); // clamped to 100
            _planet.Heal(10); // already full: no event

            CollectionAssert.AreEqual(new[] { 70, 80, 100 }, changes);
        }

        [Test]
        public void Overheal_builds_a_shield()
        {
            _planet.TakeDamage(10);

            _planet.Heal(15);

            Assert.AreEqual(100, _planet.HP);
            Assert.AreEqual(5, _planet.Shield);
        }

        [Test]
        public void Shield_stops_at_its_cap()
        {
            _planet.Heal(20);
            _planet.Heal(20);

            Assert.AreEqual(25, _planet.Shield);
        }

        [Test]
        public void Damage_drains_the_shield_before_HP()
        {
            _planet.Heal(20);
            var hp = new List<int>();
            _planet.HPChanged += hp.Add;

            _planet.TakeDamage(5);
            Assert.AreEqual(15, _planet.Shield);
            Assert.IsEmpty(hp); // the shield took it all

            _planet.TakeDamage(25);
            Assert.AreEqual(0, _planet.Shield);
            Assert.AreEqual(90, _planet.HP);
        }

        [Test]
        public void ShieldChanged_reports_each_new_value_and_reset_clears_it()
        {
            var shields = new List<int>();
            System.Action<int> onShield = shields.Add;
            GameEvents.OnShieldChanged += onShield;
            try
            {
                _planet.Heal(10);
                _planet.Heal(30);       // capped at 25
                _planet.Heal(5);        // already at the cap: no event
                _planet.TakeDamage(10);
                _planet.ResetHealth();
            }
            finally
            {
                GameEvents.OnShieldChanged -= onShield;
            }

            CollectionAssert.AreEqual(new[] { 10, 25, 15, 0 }, shields);
            Assert.AreEqual(0, _planet.Shield);
        }

        [Test]
        public void Reset_brings_a_dead_planet_back_to_full()
        {
            _planet.TakeDamage(100);

            _planet.ResetHealth();

            Assert.AreEqual(100, _planet.HP);
            Assert.IsFalse(_planet.IsDead);
        }
    }
}
