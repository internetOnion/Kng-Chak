using System.Reflection;
using KngChak.Data;
using KngChak.Effects;
using KngChak.Flow;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The real effects prefab.</summary>
    public class GameEffectsTests
    {
        private GameEffects _effects;
        private RockTypeDefinition _type;
        private GameObject _rock;

        [SetUp]
        public void SetUp()
        {
            _effects = Object.Instantiate(Resources.Load<GameEffects>(GameEffects.PrefabPath));
            _type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:RockTypeDefinition")[0]));
            // edit mode doesn't do these by itself
            Call("OnEnable");
            foreach (var system in _effects.GetComponentsInChildren<ParticleSystem>()) system.Play(false);
        }

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable");
            Object.DestroyImmediate(_effects.gameObject);
            if (_rock != null) Object.DestroyImmediate(_rock);
        }

        [Test]
        public void Better_breaks_make_more_sparks()
        {
            int ram = Sparks(BreakKind.Ram);
            Assert.Greater(ram, 0);
            Assert.Greater(Sparks(BreakKind.PushBreak), ram);
            Assert.Greater(Sparks(BreakKind.Perfect), Sparks(BreakKind.DiveBreak));
        }

        [Test]
        public void Break_shows_where_the_rock_broke()
        {
            GameEvents.RockBroken(BreakKind.Perfect, _type, new Vector2(7f, -3f));
            var particle = new ParticleSystem.Particle[1];
            System("Rings").GetParticles(particle);
            Assert.That(Vector2.Distance(particle[0].position, new Vector2(7f, -3f)), Is.LessThan(0.01f));
        }

        [Test]
        public void Biggest_effect_leaves_most_of_the_screen_free()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:RockTypeDefinition"))
            {
                var type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                _effects.Clear();
                GameEvents.RockBroken(BreakKind.Perfect, type, Vector2.zero);
                var ring = new ParticleSystem.Particle[1];
                System("Rings").GetParticles(ring);
                Assert.LessOrEqual(ring[0].startSize, 70f / 4f, type.name); // the screen is 70 units high
            }
        }

        [Test]
        public void Rock_that_gets_hot_is_sliced_once()
        {
            Rock rock = MakeRock(new Vector2(5f, 30f));
            rock.Prime(6f);
            Assert.AreEqual(2, System("Slices").particleCount); // the edge and the core
            rock.Prime(6f); // the flame is still on it
            Assert.AreEqual(2, System("Slices").particleCount);
        }

        [Test]
        public void Rock_heated_again_is_sliced_again()
        {
            Rock rock = MakeRock(new Vector2(5f, 30f));
            rock.Prime(1f);
            rock.TickPrime(2f); // cooled down
            Call("LateUpdate");
            rock.Prime(1f);
            Assert.AreEqual(4, System("Slices").particleCount);
        }

        [Test]
        public void Slice_is_on_the_rock_and_bulges_away_from_the_flame()
        {
            var rock = new Vector2(5f, 30f);
            var ship = new Vector2(20f, 25f);
            _effects.ShowSlice(_type, rock, ship);
            var particle = new ParticleSystem.Particle[1];
            System("Slices").GetParticles(particle);
            Assert.That(Vector2.Distance(particle[0].position, rock), Is.LessThan(0.01f));
            // drawn bulging up; particles turn clockwise
            Vector2 bulge = Quaternion.Euler(0f, 0f, -particle[0].rotation) * Vector2.up;
            Assert.LessOrEqual(Vector2.Angle(bulge, rock - ship), 10.1f);
        }

        [Test]
        public void Boost_leaves_a_cone_behind_the_tail_and_no_ring()
        {
            var tail = new Vector2(3f, 30f);
            Vector2 facing = Vector2.right;
            _effects.ShowBoost(tail, facing, false);
            Assert.AreEqual(0, System("Rings").particleCount);
            var particle = new ParticleSystem.Particle[1];
            Assert.AreEqual(1, System("Cones").GetParticles(particle));
            // drawn with its tip at the left end, opening right
            Vector2 opens = Quaternion.Euler(0f, 0f, -particle[0].rotation) * Vector2.right;
            Assert.That(Vector2.Angle(opens, -facing), Is.LessThan(0.1f));
            Vector2 tip = (Vector2)particle[0].position - opens * (particle[0].startSize / 2f);
            Assert.That(Vector2.Distance(tip, tail), Is.LessThan(0.01f));
        }

        [Test]
        public void Nothing_trails_behind_the_ship()
        {
            Assert.IsEmpty(_effects.GetComponentsInChildren<TrailRenderer>(true));
        }

        [Test]
        public void Clang_shows()
        {
            GameEvents.RockTooCold(new Vector2(4f, 20f));
            Assert.AreEqual(0, _effects.Alive);
            GameEvents.RockClanged();
            Assert.Greater(_effects.Alive, 0);
        }

        [Test]
        public void Rock_on_the_planet_shows_an_impact_there()
        {
            LandRock(new Vector2(0f, 11f));
            GameEvents.PlanetHit(8);
            Assert.AreEqual(1, System("Puffs").particleCount);
            Assert.AreEqual(0, System("Shards").particleCount);
        }

        [Test]
        public void Shield_that_takes_the_whole_hit_shows_shards_and_no_impact()
        {
            LandRock(new Vector2(0f, 11f));
            GameEvents.ShieldChanged(10);
            GameEvents.ShieldChanged(2);
            GameEvents.PlanetHit(8);
            Assert.Greater(System("Shards").particleCount, 0);
            Assert.AreEqual(0, System("Puffs").particleCount);
        }

        [Test]
        public void Shield_that_breaks_shows_both()
        {
            LandRock(new Vector2(0f, 11f));
            GameEvents.ShieldChanged(3);
            GameEvents.ShieldChanged(0);
            GameEvents.PlanetHit(8);
            Assert.Greater(System("Shards").particleCount, 0);
            Assert.AreEqual(1, System("Puffs").particleCount);
        }

        [Test]
        public void Hit_without_a_rock_shows_one_ring_round_the_planet()
        {
            GameEvents.PlanetHit(20);
            Assert.AreEqual(1, _effects.Alive);
            Assert.AreEqual(1, System("Rings").particleCount);
        }

        [Test]
        public void New_run_and_title_clear_everything()
        {
            GameEvents.RockBroken(BreakKind.Perfect, _type, Vector2.one);
            GameEvents.RunStarted();
            Assert.AreEqual(0, _effects.Alive);

            GameEvents.RockBroken(BreakKind.Perfect, _type, Vector2.one);
            GameEvents.ReturnedToTitle();
            Assert.AreEqual(0, _effects.Alive);
        }

        [Test]
        public void Stays_cheap_on_a_phone()
        {
            for (int i = 0; i < 50; i++) GameEvents.RockBroken(BreakKind.Perfect, _type, Vector2.one * i);
            Assert.LessOrEqual(_effects.Alive, 300);

            Material shared = System("Sparks").GetComponent<ParticleSystemRenderer>().sharedMaterial;
            foreach (var renderer in _effects.GetComponentsInChildren<ParticleSystemRenderer>())
                Assert.AreSame(shared, renderer.sharedMaterial, renderer.name);
        }

        private int Sparks(BreakKind kind)
        {
            _effects.Clear();
            GameEvents.RockBroken(kind, _type, Vector2.zero);
            return System("Sparks").particleCount;
        }

        private Rock MakeRock(Vector2 position)
        {
            _rock = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rock.prefab"), position, Quaternion.identity);
            return _rock.GetComponent<Rock>();
        }

        private void LandRock(Vector2 position) =>
            typeof(Rock).GetField("_landed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(MakeRock(position), true);

        private ParticleSystem System(string child) => _effects.transform.Find(child).GetComponent<ParticleSystem>();

        private void Call(string method) =>
            typeof(GameEffects).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_effects, null);
    }
}
