using System.Linq;
using KngChak.Data;
using NUnit.Framework;
using UnityEditor;

namespace KngChak.Tests
{
    // Checks the real waves of the main run, so a tuning change that breaks a rule fails here
    public class WaveDefinitionTests
    {
        private const string WavesPath = "Assets/_Game/Data/Waves/WaveDefinition_0";

        [TestCase(1, 26)]
        [TestCase(2, 34)]
        [TestCase(3, 40)]
        public void Total_is_the_sum_of_the_sections(int wave, int total) =>
            Assert.AreEqual(total, Load(wave).TotalRocks);

        [Test]
        public void Every_rock_uses_the_interval_of_its_section()
        {
            WaveDefinition wave = Load(1);

            float[] intervals = Enumerable.Range(0, wave.TotalRocks).Select(wave.IntervalAfter).ToArray();

            float[] expected = wave.Sections.SelectMany(s => Enumerable.Repeat(s.SpawnInterval, s.Rocks)).ToArray();
            CollectionAssert.AreEqual(expected, intervals);
            Assert.AreEqual(0f, wave.IntervalAfter(wave.TotalRocks));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void The_finale_is_the_fastest_section(int wave)
        {
            WaveSection[] sections = Load(wave).Sections;

            Assert.AreEqual(sections.Min(s => s.SpawnInterval), sections.Last().SpawnInterval);
        }

        // otherwise a combo could never survive the lull
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void No_spawn_gap_is_longer_than_the_combo_window(int wave)
        {
            float window = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset").ComboWindow;

            Assert.Less(Load(wave).Sections.Max(s => s.SpawnInterval), window);
        }

        [Test]
        public void New_rock_types_come_first_in_their_wave()
        {
            Assert.AreEqual("Comet", Load(2).TypeFor(0).DisplayName);
            Assert.AreEqual("Cluster", Load(3).TypeFor(0).DisplayName);
            Assert.AreEqual("Iron", Load(3).TypeFor(1).DisplayName);
            Assert.IsNotNull(Load(3).TypeFor(2)); // from the mix again
        }

        [Test]
        public void Section_mix_replaces_the_wave_mix()
        {
            WaveDefinition wave = Load(3);
            int lullStart = wave.Sections.TakeWhile(s => !s.KeepsGaps).Sum(s => s.Rocks);

            var types = Enumerable.Range(0, 200).Select(_ => wave.TypeFor(lullStart).DisplayName).Distinct();

            CollectionAssert.IsSubsetOf(types, new[] { "Rock", "Iron" }); // no comets or clusters in wave 3's lull
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Only_the_lull_keeps_its_gaps_once_the_sky_is_empty(int number)
        {
            WaveDefinition wave = Load(number);

            for (int i = 0; i < wave.TotalRocks; i++)
            {
                WaveSection section = wave.SectionOf(i, out _);
                float expected = section.Name == "Lull" ? section.SpawnInterval : wave.EmptyInterval;
                Assert.AreEqual(expected, wave.EmptyIntervalAfter(i), $"rock {i} in {section.Name}");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Clearing_a_wave_heals_the_planet(int wave) => Assert.Greater(Load(wave).ClearHeal, 0);

        private static WaveDefinition Load(int wave) =>
            AssetDatabase.LoadAssetAtPath<WaveDefinition>($"{WavesPath}{wave}.asset");
    }
}
