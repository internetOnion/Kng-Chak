using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The real golden rock type against the spear, and as a wave's bonus rock.</summary>
    public class GoldenRockTests
    {
        private const string RocksPath = "Assets/_Game/Data/Rocks/";

        private readonly List<Object> _made = new List<Object>();
        private readonly List<int> _heals = new List<int>();
        private readonly List<BreakKind> _breaks = new List<BreakKind>();
        private int _tooCold;
        private int _cleared;
        private ShipController _ship;
        private ShipRam _ram;
        private RockSpawner _spawner;
        private RockTypeDefinition _golden;
        private string _savedPrefix;

        [SetUp]
        public void SetUp()
        {
            // the aim assist reads the player's setting: never touch the real one
            _savedPrefix = Settings.KeyPrefix;
            Settings.KeyPrefix = "kc.test.";
            Settings.Clear();

            _heals.Clear();
            _breaks.Clear();
            _tooCold = _cleared = 0;
            GameEvents.OnPlanetHealRequested += LogHeal;
            GameEvents.OnRockBroken += LogBreak;
            GameEvents.OnRockTooCold += CountCold;
            GameEvents.OnWaveCleared += CountCleared;

            _golden = LoadType("Golden");
            var arena = Make(ScriptableObject.CreateInstance<ArenaConfig>());

            var ship = Make(new GameObject("Ship"));
            _ship = ship.AddComponent<ShipController>(); // faces +Y
            _ram = ship.AddComponent<ShipRam>();
            Set(_ram, "_config", p => p.objectReferenceValue = Make(ScriptableObject.CreateInstance<CombatConfig>()));
            Set(_ship, "_config", p => p.objectReferenceValue = Make(ScriptableObject.CreateInstance<ShipConfig>()));
            Set(_ship, "_arena", p => p.objectReferenceValue = arena);

            Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            _spawner = Make(new GameObject("Spawner")).AddComponent<RockSpawner>();
            Set(_spawner, "_rockPrefab", p => p.objectReferenceValue = RockPrefab);
            Set(_spawner, "_arena", p => p.objectReferenceValue = arena);
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnPlanetHealRequested -= LogHeal;
            GameEvents.OnRockBroken -= LogBreak;
            GameEvents.OnRockTooCold -= CountCold;
            GameEvents.OnWaveCleared -= CountCleared;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            foreach (var piece in Object.FindObjectsByType<RockPiece>(FindObjectsSortMode.None)) Object.DestroyImmediate(piece.gameObject);
            Settings.Clear();
            Settings.KeyPrefix = _savedPrefix;
        }

        [TestCase(false, false)] // plain ram
        [TestCase(true, false)]  // would be a push break
        [TestCase(false, true)]  // would be a dive break
        public void Anything_less_than_a_PERFECT_leaves_it_whole(bool primed, bool diving)
        {
            Rock rock = MakeGolden(new Vector2(0f, 1f), primed);
            StartBoost(diving);

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            CollectionAssert.IsEmpty(_heals);
            Assert.IsTrue(_ship.IsBlinking);
            Assert.AreEqual(primed ? 0 : 1, _tooCold); // only a cold one needs heating
        }

        [Test]
        public void A_PERFECT_breaks_it_and_heals_15_in_all()
        {
            Rock rock = MakeGolden(new Vector2(0f, 1f), primed: true);
            StartBoost(slingshot: true);

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
            CollectionAssert.AreEqual(new[] { BreakKind.Perfect }, _breaks);
            CollectionAssert.AreEqual(new[] { 15 }, _heals);
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void Aim_assist_only_turns_to_it_when_it_can_break(bool diving, bool turns)
        {
            Rock rock = MakeGolden(new Vector2(0.8f, 5f), primed: true);
            StartBoost(diving);

            _ram.AssistAim(new[] { rock }, 1f);

            Assert.AreEqual(turns, _ship.Facing != Vector2.up);
        }

        [Test]
        public void It_does_the_planet_no_damage_and_the_flame_cannot_move_it()
        {
            Assert.AreEqual(0, _golden.DamagePercent);
            Assert.AreEqual(0f, _golden.PushMass);
        }

        [Test]
        public void Every_sprite_has_its_cracks_and_pieces()
        {
            Assert.AreEqual(3, _golden.Sprites.Length);
            foreach (Sprite sprite in _golden.Sprites)
            {
                RockLook look = _golden.LookFor(sprite);
                Assert.AreEqual(sprite.name + "_prime", look.Prime.name);
                Assert.AreEqual(3, look.Pieces.Length);
                Assert.AreEqual(look.Pieces.Length, look.PieceOffsets.Length);
                Assert.IsTrue(look.Pieces.All(p => p != null && p.name.StartsWith(sprite.name + "_piece")));
            }
        }

        [Test]
        public void Bonus_rock_comes_on_top_of_the_waves_rocks_and_the_wave_waits_for_it()
        {
            _spawner.StartWave(MakeWave(rocks: 4, chance: 1f), 1);
            for (int i = 0; i < 4; i++) Step();

            Rock[] all = _spawner.ActiveRocks.ToArray();
            Assert.AreEqual(5, all.Length);
            Rock golden = all.Single(rock => rock.RockType == _golden);
            Assert.AreNotSame(golden, all[0]);

            foreach (Rock rock in all.Where(rock => rock != golden)) rock.Break(BreakKind.Ram);
            Step();
            Assert.AreEqual(0, _cleared);

            golden.Break(BreakKind.Perfect);
            Step();
            Assert.AreEqual(1, _cleared);
        }

        [Test]
        public void No_bonus_rock_without_a_chance_for_it()
        {
            _spawner.StartWave(MakeWave(rocks: 4, chance: 0f), 1);
            for (int i = 0; i < 4; i++) Step();

            Assert.IsFalse(_spawner.ActiveRocks.Any(rock => rock.RockType == _golden));
        }

        [Test]
        public void The_threat_marker_skips_it()
        {
            _spawner.StartWave(MakeWave(rocks: 2, chance: 1f), 1);
            Step();
            Step();
            Rock golden = _spawner.ActiveRocks.Single(rock => rock.RockType == _golden);
            golden.transform.position = new Vector2(0f, 12f); // the closest by far

            Assert.IsNotNull(_spawner.SoonestImpact);
            Assert.AreNotSame(golden, _spawner.SoonestImpact);
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        public void Golden_rocks_are_a_rare_extra_in_waves_2_and_3(int number, bool has)
        {
            var wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>($"Assets/_Game/Data/Waves/WaveDefinition_0{number}.asset");

            Assert.AreEqual(has ? _golden : null, wave.BonusRock);
            if (has) Assert.That(wave.BonusChance, Is.GreaterThan(0f).And.LessThan(1f));
        }

        private static Rock RockPrefab => AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab");

        private static RockTypeDefinition LoadType(string name) =>
            AssetDatabase.LoadAssetAtPath<RockTypeDefinition>($"{RocksPath}RockType_{name}.asset");

        private Rock MakeGolden(Vector2 position, bool primed)
        {
            Rock rock = Object.Instantiate(RockPrefab, position, Quaternion.identity);
            Make(rock.gameObject);
            rock.Init(_golden);
            if (primed) rock.Prime();
            return rock;
        }

        // Plain rocks with a golden one as the bonus
        private WaveDefinition MakeWave(int rocks, float chance)
        {
            var wave = Make(ScriptableObject.CreateInstance<WaveDefinition>());
            Set(wave, "<MaxInFlight>k__BackingField", p => p.intValue = rocks + 1); // the bonus rock takes a place too
            Set(wave, "<BonusRock>k__BackingField", p => p.objectReferenceValue = _golden);
            Set(wave, "<BonusChance>k__BackingField", p => p.floatValue = chance);
            Set(wave, "<Sections>k__BackingField", p =>
            {
                p.arraySize = 1;
                p.GetArrayElementAtIndex(0).FindPropertyRelative("<Rocks>k__BackingField").intValue = rocks;
            });
            Set(wave, "<RockMix>k__BackingField", p =>
            {
                p.arraySize = 1;
                SerializedProperty entry = p.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("<Type>k__BackingField").objectReferenceValue = LoadType("Rock");
                entry.FindPropertyRelative("<Weight>k__BackingField").floatValue = 1f;
            });
            return wave;
        }

        // One spawner frame, with the spawn timer already run out
        private void Step()
        {
            typeof(RockSpawner).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_spawner, 0f);
            typeof(RockSpawner).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_spawner, null);
        }

        private void StartBoost(bool slingshot)
        {
            typeof(ShipController).GetField("_burstIsSlingshot", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_ship, slingshot);
            typeof(ShipController).GetProperty(nameof(ShipController.IsBoosting)).SetValue(_ship, true);
            _ram.TickSpear(0f);
        }

        private void LogHeal(int amount) => _heals.Add(amount);
        private void LogBreak(BreakKind kind, RockTypeDefinition type, Vector2 position) => _breaks.Add(kind);
        private void CountCold(Vector2 position) => _tooCold++;
        private void CountCleared(int wave) => _cleared++;

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void Set(Object target, string name, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            set(so.FindProperty(name));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
