using System.Linq;
using KngChak.Audio;
using KngChak.Flow;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class GameMusicTests
    {
        private static SoundBank Bank => Resources.Load<SoundBank>(GameSounds.BankPath);

        [Test]
        public void Every_track_is_set_and_goes_through_the_music_group()
        {
            Assert.IsNotNull(Bank.MenuMusic);
            Assert.IsNotNull(Bank.BossMusic);
            Assert.AreEqual(3, Bank.WaveLayers.Length);
            Assert.IsTrue(Bank.WaveLayers.All(l => l != null));
            Assert.AreSame(Bank.Mixer, Bank.MusicGroup.audioMixer);
            Assert.AreNotSame(Bank.SfxGroup, Bank.MusicGroup);
        }

        [Test]
        public void Wave_layers_are_the_same_length_so_they_stay_in_step()
        {
            Assert.AreEqual(1, Bank.WaveLayers.Select(l => l.samples).Distinct().Count());
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(9, 3)] // endless keeps the most intense music
        public void Each_wave_adds_a_layer(int wave, int layers)
        {
            Assert.AreEqual(layers, Enumerable.Range(0, 3).Count(i => GameMusic.LayerIsOn(i, wave)));
        }

        [TestCase(GameFlow.State.Start, false, GameMusic.Track.Menu)]
        [TestCase(GameFlow.State.Playing, false, GameMusic.Track.Waves)]
        [TestCase(GameFlow.State.Paused, false, GameMusic.Track.Waves)]
        [TestCase(GameFlow.State.Playing, true, GameMusic.Track.Boss)]
        [TestCase(GameFlow.State.Paused, true, GameMusic.Track.Boss)]
        [TestCase(GameFlow.State.GameOver, false, GameMusic.Track.Menu)]
        [TestCase(GameFlow.State.WaveCleared, false, GameMusic.Track.Menu)]
        public void Each_moment_has_its_track(GameFlow.State state, bool inferno, GameMusic.Track expected)
        {
            Assert.AreEqual(expected, GameMusic.TrackFor(state, inferno));
        }
    }
}
