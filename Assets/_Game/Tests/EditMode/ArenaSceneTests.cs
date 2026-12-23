using System.Linq;
using KngChak.Arena;
using KngChak.Combat;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using KngChak.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KngChak.Tests
{
    /// <summary>Arena is the scene players get: it's in the build, has every part of the game, and plays the real run.</summary>
    public class ArenaSceneTests
    {
        private const string ScenePath = "Assets/_Game/_Scenes/Arena.unity";

        [SetUp]
        public void SetUp() => EditorSceneManager.OpenScene(ScenePath);

        [TearDown]
        public void TearDown() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

        [Test]
        public void Is_the_only_scene_in_the_build()
        {
            CollectionAssert.AreEqual(new[] { ScenePath }, EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
        }

        [Test]
        public void Has_one_of_every_part_of_the_game()
        {
            AssertOne<ArenaCamera>();
            AssertOne<ArenaRings>();
            AssertOne<PlanetHealth>();
            AssertOne<PlanetArt>();
            AssertOne<ShipController>();
            AssertOne<ShipArt>();
            AssertOne<FlameView>();
            AssertOne<ComboChain>();
            AssertOne<RockSpawner>();
            AssertOne<WaveDirector>();
            AssertOne<GameFlow>();
            AssertOne<EventSystem>();
            AssertOne<TitleScreen>();
            AssertOne<ResultsScreen>();
            AssertOne<PauseMenu>();
            AssertOne<SettingsPanel>();
            AssertOne<Hud>();
            AssertOne<Radar>();
            AssertOne<FuelArc>();
            AssertOne<ThreatMarker>();
            AssertOne<BreakCallouts>();
        }

        [Test]
        public void Has_no_missing_scripts()
        {
            foreach (var part in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject), part.name);
        }

        [Test]
        public void Plays_the_main_run()
        {
            var run = new SerializedObject(Object.FindAnyObjectByType<WaveDirector>()).FindProperty("_run").objectReferenceValue;
            Assert.AreEqual("RunDefinition_Main", run.name);
        }

        private static void AssertOne<T>() where T : Component =>
            Assert.AreEqual(1, Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, typeof(T).Name);
    }
}
