using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>Plays the real Inferno prefab with its real config, ticking it by hand because Update doesn't run in edit mode.</summary>
    public class InfernoTests
    {
        private const float Dt = 0.05f;

        private readonly List<Object> _made = new List<Object>();
        private InfernoConfig _config;
        private ArenaConfig _arena;
        private PlanetHealth _planet;
        private RockSpawner _spawner;
        private Inferno _boss;
        private int _beaten;

        private float Edge => _arena.ArenaRadius + _config.BodyRadius;
        private float Contact => _arena.PlanetRadius + _config.BodyRadius;

        [SetUp]
        public void SetUp()
        {
            _beaten = 0;
            GameEvents.OnInfernoBeaten += CountBeaten;
            _config = AssetDatabase.LoadAssetAtPath<InfernoConfig>("Assets/_Game/Data/InfernoConfig.asset");
            _arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>("Assets/_Game/Data/ArenaConfig.asset");
            _planet = Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            _spawner = Make(new GameObject("Spawner")).AddComponent<RockSpawner>();
            Set(_spawner, "_rockPrefab", AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab"));
            Set(_spawner, "_arena", _arena);

            _boss = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Inferno>("Assets/_Game/Prefabs/Inferno.prefab"));
            Make(_boss.gameObject);
            Call("OnEnable");
            GameEvents.InfernoStarted();
        }

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable"); // or HasInferno stays true for the other tests
            GameEvents.OnInfernoBeaten -= CountBeaten;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Enters_at_the_arena_edge_with_six_cold_plates()
        {
            Assert.AreEqual(Inferno.Phase.Armour, _boss.Current);
            Assert.AreEqual(Edge, _boss.Distance, 1e-3f);
            Assert.AreEqual(6, _boss.Plates.Count);
            Assert.IsTrue(_boss.Plates.All(plate => plate.RockType.NeedsPrime && !plate.IsPrimed));
            CollectionAssert.IsSubsetOf(_boss.Plates, _spawner.ActiveRocks); // so the radar and the aim assist see them
        }

        [TestCase(Inferno.Phase.Armour, 90f)]
        [TestCase(Inferno.Phase.BurnOff, 60f)]
        [TestCase(Inferno.Phase.Core, 40f)]
        public void Reaches_the_planet_in_the_phases_time_and_does_40(Inferno.Phase phase, float seconds)
        {
            GoTo(phase);
            if (phase == Inferno.Phase.Core) Run(_config.CoreMoveSeconds + Dt);
            float distance = _boss.Distance;

            Run(seconds - 1f);
            Assert.AreEqual(100, _planet.HP);
            Assert.Less(_boss.Distance, distance);
            Run(1.5f);
            Assert.AreEqual(60, _planet.HP);
        }

        [Test]
        public void Bounces_back_to_the_edge_and_broken_plates_stay_broken()
        {
            BreakPlates(2);
            Run(90.5f);
            Assert.AreEqual(60, _planet.HP);

            RunUntilFalling();
            Assert.AreEqual(Edge, _boss.Distance, 0.1f);
            Assert.AreEqual(4, _boss.Plates.Count);
            Assert.AreEqual(Inferno.Phase.Armour, _boss.Current);

            Run(80f); // the next descent takes its whole time again
            Assert.AreEqual(60, _planet.HP);
        }

        [Test]
        public void Burn_off_starts_after_half_the_plates()
        {
            BreakPlates(2);
            Assert.AreEqual(Inferno.Phase.Armour, _boss.Current);

            BreakPlates(1);
            Assert.AreEqual(Inferno.Phase.BurnOff, _boss.Current);
        }

        [Test]
        public void Burn_off_sheds_a_comet_or_cluster_every_4_seconds_that_the_spawner_knows()
        {
            Run(5f);
            Assert.IsEmpty(Shed()); // not while it still has its armour

            GoTo(Inferno.Phase.BurnOff);
            Run(12.1f);

            Rock[] shed = Shed();
            Assert.AreEqual(3, shed.Length);
            Assert.IsTrue(shed.All(rock => rock.RockType.DisplayName is "Comet" or "Cluster"));
        }

        [Test]
        public void A_shed_cluster_still_splits()
        {
            var cluster = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>("Assets/_Game/Data/Rocks/RockType_Cluster.asset");
            Rock rock = _spawner.Shed(cluster, new Vector2(30f, 0f));

            rock.Break(BreakKind.Ram);

            Assert.AreEqual(cluster.SplitCount, Shed().Count(piece => piece.RockType == cluster.SplitInto));
        }

        [Test]
        public void The_core_opens_where_the_orbit_flare_reaches_it()
        {
            GoTo(Inferno.Phase.Core);
            Run(_config.CoreMoveSeconds + Dt);

            var combat = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset");
            Assert.Less(_boss.Distance, _arena.OrbitTrackRadius + combat.FlareReach);
            Assert.Greater(_boss.Distance, Contact);
        }

        [Test]
        public void The_orbit_flare_holds_the_core_but_not_the_armour()
        {
            foreach (Rock plate in _boss.Plates) plate.Hang(100f);
            float before = _boss.Distance;
            Run(1f);
            Assert.Less(_boss.Distance, before);

            GoTo(Inferno.Phase.Core);
            Run(_config.CoreMoveSeconds + Dt);
            _boss.Core.Hang(2f);
            before = _boss.Distance;
            Run(1f);
            Assert.AreEqual(before, _boss.Distance);

            _boss.Core.TickHang(2f);
            Run(1f);
            Assert.Less(_boss.Distance, before);
        }

        [Test]
        public void Three_PERFECTs_beat_it_on_the_tick_after_the_last_one()
        {
            GoTo(Inferno.Phase.Core);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(0, _beaten);
                Assert.IsTrue(_boss.Core.RockType.PerfectOnly);
                Assert.AreEqual($"kc_inferno_core_{i + 1}", _boss.Core.GetComponent<SpriteRenderer>().sprite.name);
                _boss.Core.Break(BreakKind.Perfect);
            }
            Assert.AreEqual(0, _beaten); // the last PERFECT still has to score

            _boss.Tick(Dt);
            _boss.Tick(Dt);

            Assert.AreEqual(1, _beaten);
            Assert.AreEqual(Inferno.Phase.None, _boss.Current);
        }

        [Test]
        public void One_dive_cannot_crack_the_core_twice()
        {
            var combat = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset");
            GoTo(Inferno.Phase.Core);

            _boss.Core.Break(BreakKind.Perfect);

            var hitCircle = _boss.Core.GetComponent<CircleCollider2D>();
            Assert.IsFalse(hitCircle.enabled);
            _boss.Core.TickSafe(combat.SpearWindow); // the spear of that dive is in again
            Assert.IsFalse(hitCircle.enabled);
            _boss.Core.TickSafe(_config.CoreSafeSeconds);
            Assert.IsTrue(hitCircle.enabled);
        }

        [Test]
        public void An_impact_that_kills_the_planet_ends_the_boss_too()
        {
            _planet.TakeDamage(70);

            Run(95f);

            Assert.IsTrue(_planet.IsDead);
            Assert.AreEqual(Inferno.Phase.None, _boss.Current);
            Assert.IsEmpty(_boss.Plates);
            Assert.AreEqual(0, _beaten);
        }

        [Test]
        public void A_new_run_puts_it_away_and_the_next_fight_starts_fresh()
        {
            GoTo(Inferno.Phase.Core);
            _boss.Core.Break(BreakKind.Perfect);

            Call("Stop"); // what RunStarted does
            Assert.AreEqual(Inferno.Phase.None, _boss.Current);
            Assert.IsNull(_boss.Core);

            _boss.Begin();
            Assert.AreEqual(6, _boss.Plates.Count);
            GoTo(Inferno.Phase.Core);
            Assert.AreEqual("kc_inferno_core_1", _boss.Core.GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void Quitting_to_the_title_puts_it_away()
        {
            GameEvents.ReturnedToTitle();

            Assert.AreEqual(Inferno.Phase.None, _boss.Current);
            Assert.IsEmpty(_boss.Plates);
            Assert.IsTrue(_boss.GetComponentsInChildren<SpriteRenderer>().All(sprite => !sprite.enabled));
        }

        [Test]
        public void Every_part_has_its_own_sprite_and_cracks()
        {
            foreach (RockTypeDefinition type in new[] { _config.Plate, _config.Core })
                foreach (Sprite sprite in type.Sprites)
                    Assert.AreEqual(sprite.name + "_prime", type.LookFor(sprite).Prime.name);
            Assert.AreEqual(_config.Plate.Sprites.Length, _config.PlateOffsets.Length);
            Assert.AreEqual(3, _config.Core.Sprites.Length);
            Assert.AreEqual(3, _config.Bodies.Length);
        }

        private void GoTo(Inferno.Phase phase)
        {
            if (phase >= Inferno.Phase.BurnOff) BreakPlates(_boss.Plates.Count - _config.BurnOffPlates);
            if (phase == Inferno.Phase.Core) BreakPlates(_boss.Plates.Count);
            Assert.AreEqual(phase, _boss.Current);
        }

        private void BreakPlates(int count)
        {
            for (int i = 0; i < count; i++) _boss.Plates[0].Break(BreakKind.PushBreak);
        }

        private void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) _boss.Tick(Dt);
        }

        // Past the bounce it is in now
        private void RunUntilFalling() => Run(_config.BounceSeconds - 0.5f + Dt);

        // The spawner's rocks that aren't parts of the boss
        private Rock[] Shed() => _spawner.ActiveRocks.Where(rock => rock.transform.parent == _spawner.transform).ToArray();

        private void CountBeaten() => _beaten++;

        private void Call(string method) =>
            typeof(Inferno).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_boss, null);

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void Set(Object target, string name, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(name).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
