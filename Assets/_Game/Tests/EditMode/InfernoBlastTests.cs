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
    /// <summary>What the Inferno leaves behind: pieces of its plates and core, and the blast at the end.</summary>
    public class InfernoBlastTests
    {
        private GameEffects _effects;
        private InfernoBlast _blast;
        private GameObject _boss;

        [SetUp]
        public void SetUp()
        {
            _boss = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Inferno.prefab"), new Vector3(0f, 22f, 0f), Quaternion.identity);
            _effects = Object.Instantiate(Resources.Load<GameEffects>(GameEffects.PrefabPath));
            _blast = _effects.GetComponentInChildren<InfernoBlast>();
            Call("OnEnable"); // edit mode doesn't do these by itself
            foreach (var system in _effects.GetComponentsInChildren<ParticleSystem>()) system.Play(false);
        }

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable");
            Object.DestroyImmediate(_effects.gameObject);
            Object.DestroyImmediate(_boss);
        }

        [Test]
        public void Plates_and_the_first_two_cores_break_into_pieces()
        {
            var config = AssetDatabase.LoadAssetAtPath<InfernoConfig>("Assets/_Game/Data/InfernoConfig.asset");
            foreach (RockLook look in config.Plate.Looks) AssertPieces(look);
            AssertPieces(config.Core.Looks[0]);
            AssertPieces(config.Core.Looks[1]);
            Assert.IsEmpty(config.Core.Looks[2].Pieces); // the whole boss blows up instead
        }

        [Test]
        public void Beaten_boss_blows_up_where_it_was_and_is_gone_after()
        {
            GameEvents.InfernoBeaten();
            Assert.IsTrue(_blast.IsPlaying);
            Assert.That(Vector2.Distance(_blast.transform.position, _boss.transform.position), Is.LessThan(0.01f));
            Assert.Greater(VisibleSprites, 1);

            int bursts = 0;
            _blast.Burst += _ => bursts++;
            for (float t = 0f; t < InfernoBlast.Seconds + 0.1f; t += 0.05f) _blast.Tick(0.05f);
            Assert.AreEqual(InfernoBlast.BurstTimes.Length, bursts);
            Assert.Greater(_effects.Alive, 0);
            Assert.IsFalse(_blast.IsPlaying);
            Assert.AreEqual(0, VisibleSprites);
        }

        [Test]
        public void Blast_runs_while_time_is_frozen_and_the_next_effects_do_not()
        {
            GameEvents.InfernoBeaten();
            Assert.IsTrue(RunsUnscaled);
            GameEvents.EndlessRequested();
            Assert.IsFalse(RunsUnscaled);
        }

        [Test]
        public void New_run_stops_the_blast()
        {
            GameEvents.InfernoBeaten();
            GameEvents.RunStarted();
            Assert.IsFalse(_blast.IsPlaying);
            Assert.AreEqual(0, VisibleSprites);
            Assert.IsFalse(RunsUnscaled);
        }

        private static void AssertPieces(RockLook look)
        {
            Assert.AreEqual(3, look.Pieces.Length);
            Assert.AreEqual(3, look.PieceOffsets.Length);
            CollectionAssert.AllItemsAreNotNull(look.Pieces);
        }

        private bool RunsUnscaled => _effects.GetComponentInChildren<ParticleSystem>().main.useUnscaledTime;

        private int VisibleSprites
        {
            get
            {
                int count = 0;
                foreach (var sprite in _blast.GetComponentsInChildren<SpriteRenderer>()) if (sprite.enabled) count++;
                return count;
            }
        }

        private void Call(string method) =>
            typeof(GameEffects).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_effects, null);
    }
}
