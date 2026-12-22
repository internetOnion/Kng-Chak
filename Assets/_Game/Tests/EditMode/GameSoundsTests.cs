using System;
using KngChak.Audio;
using KngChak.Data;
using KngChak.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class GameSoundsTests
    {
        private static SoundBank Bank => Resources.Load<SoundBank>(GameSounds.BankPath);

        [Test]
        public void Every_sound_has_a_clip_and_can_be_heard()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                SoundBank.Sound sound = Bank.Find(id);
                Assert.IsNotNull(sound, id.ToString());
                Assert.IsNotNull(sound.Clip, id.ToString());
                Assert.Greater(sound.Volume, 0f, id.ToString());
            }
            Assert.IsNotNull(Bank.EngineLoop);
            Assert.IsNotNull(Bank.FlameLoop);
        }

        [Test]
        public void Sfx_and_music_volume_are_separate_on_the_mixer()
        {
            Assert.IsNotNull(Bank.SfxGroup);
            Assert.AreSame(Bank.Mixer, Bank.SfxGroup.audioMixer);
            Assert.IsTrue(Bank.Mixer.GetFloat(GameSounds.SfxVolumeParam, out _));
            Assert.IsTrue(Bank.Mixer.GetFloat(GameSounds.MusicVolumeParam, out _));
        }

        [TestCase("Rock", BreakKind.Ram, SoundId.RockBreak)]
        [TestCase("Rock", BreakKind.PushBreak, SoundId.RockBreak)]
        [TestCase("Rock", BreakKind.Perfect, SoundId.Perfect)]
        [TestCase("Cluster", BreakKind.PushBreak, SoundId.RockSplit)]
        [TestCase("Cluster", BreakKind.Perfect, SoundId.Perfect)]
        public void A_break_picks_its_sound(string typeName, BreakKind kind, SoundId expected)
        {
            var type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>($"Assets/_Game/Data/Rocks/RockType_{typeName}.asset");

            Assert.AreEqual(expected, GameSounds.ForBreak(kind, type));
        }

        [TestCase(30, 22, true)]
        [TestCase(26, 25, true)]
        [TestCase(22, 14, false)]  // already low
        [TestCase(22, 30, false)]  // healed
        [TestCase(8, 0, false)]    // game over has its own sound
        [TestCase(30, 0, false)]
        public void The_alarm_plays_once_when_hp_gets_low(int before, int now, bool plays)
        {
            Assert.AreEqual(plays, GameSounds.JustGotLow(before, now));
        }

        [Test]
        public void Volume_settings_turn_into_decibels()
        {
            Assert.AreEqual(0f, GameSounds.ToDecibels(1f), 1e-3f);
            Assert.AreEqual(-6.02f, GameSounds.ToDecibels(0.5f), 1e-2f);
            Assert.AreEqual(-80f, GameSounds.ToDecibels(0f));
        }
    }
}
