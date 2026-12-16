using System.Collections.Generic;
using KngChak.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class WaveDefinitionTests
    {
        private const int Picks = 10000;

        private readonly List<Object> _made = new List<Object>();
        private Random.State _randomState;
        private WaveDefinition _wave;
        private RockTypeDefinition _common;
        private RockTypeDefinition _rare;

        [SetUp]
        public void SetUp()
        {
            _randomState = Random.state;
            Random.InitState(57); // the same picks every time the tests run
            _wave = Make<WaveDefinition>();
            _common = Make<RockTypeDefinition>();
            _rare = Make<RockTypeDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            Random.state = _randomState;
            foreach (var o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Picks_follow_the_weights()
        {
            SetMix((_common, 3f), (_rare, 1f));

            int common = 0;
            for (int i = 0; i < Picks; i++)
            {
                RockTypeDefinition picked = _wave.PickRockType();
                Assert.IsNotNull(picked);
                if (picked == _common) common++;
            }

            Assert.That(common / (float)Picks, Is.EqualTo(0.75f).Within(0.02f));
        }

        [Test]
        public void Empty_and_zero_weight_entries_are_never_picked()
        {
            SetMix((null, 5f), (_rare, 0f), (_common, 1f), (_rare, 0f), (null, 5f));

            for (int i = 0; i < Picks; i++)
                Assert.AreSame(_common, _wave.PickRockType());
        }

        [Test]
        public void Empty_mix_picks_nothing()
        {
            SetMix();

            Assert.IsNull(_wave.PickRockType());
        }

        [Test]
        public void Mix_with_nothing_to_pick_picks_nothing()
        {
            SetMix((null, 1f), (_common, 0f));

            Assert.IsNull(_wave.PickRockType());
        }

        private void SetMix(params (RockTypeDefinition type, float weight)[] mix)
        {
            var so = new SerializedObject(_wave);
            SerializedProperty entries = so.FindProperty("<RockMix>k__BackingField");
            entries.arraySize = mix.Length;
            for (int i = 0; i < mix.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("<Type>k__BackingField").objectReferenceValue = mix[i].type;
                entry.FindPropertyRelative("<Weight>k__BackingField").floatValue = mix[i].weight;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _made.Add(asset);
            return asset;
        }
    }
}
